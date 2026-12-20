using EventosTI.API.DTOs;
using EventosTI.API.Hubs;
using EventosTI.API.Repositories;
using EventosTI.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info.Title = "EventosTI API";
        document.Info.Version = "v1";
        document.Info.Description =
            "Servicios REST para la gestión de eventos tecnológicos.";

        document.Components ??= new OpenApiComponents();

        document.Components.SecuritySchemes ??=
            new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] =
            new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            };

        return Task.CompletedTask;
    });

    options.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;

        if (metadata.OfType<IAuthorizeData>().Any()
            && !metadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security ??= [];

            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(
                    "Bearer", context.Document)] = []
            });
        }

        return Task.CompletedTask;
    });
});

builder.Services.AddSignalR();
builder.Services.AddGrpc();

builder.Services.AddScoped<IEventoRepository, EventoRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IGestionRepository, GestionRepository>();

builder.Services.AddScoped<IEventoService, EventoService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IGestionService, GestionService>();

builder.Services.AddScoped<EventosTI.API.Repositories.IPanelRepository, EventosTI.API.Repositories.PanelRepository>();
builder.Services.AddScoped<EventosTI.API.Services.PanelService>();
builder.Services.AddScoped<EventosTI.API.Services.PanelCuentaFilter>();

builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(
    options => options.Filters.AddService<EventosTI.API.Services.PanelCuentaFilter>());

builder.Services.AddScoped<IPasswordHasher<UsuarioDTO>,
    PasswordHasher<UsuarioDTO>>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Cliente", policy =>
    {
        policy.WithOrigins(builder.Configuration["ClienteUrl"]!, "http://localhost:5202")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;

        var status = error switch
        {
            SqlException sql when sql.Number is 2601 or 2627 => 409,
            SqlException sql when sql.Number >= 50001
                && sql.Number <= 50010 => 400,
            ArgumentException => 400,
            _ => 500
        };

        var mensaje = status switch
        {
            409 => "El registro ya existe.",
            400 => error?.Message,
            _ => "Ocurrió un error interno en el servidor."
        };

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new { mensaje });
    });
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/openapi/v1.json", "EventosTI API v1");

        options.DocumentTitle = "EventosTI - Documentación REST";
    });
}

app.UseHttpsRedirection();
app.UseCors("Cliente");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<EventosHub>("/hubs/eventos");
app.MapGrpcService<EventosGrpcService>();

using (var scope = app.Services.CreateScope())
{
    var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
    await auth.InicializarAdministradorAsync();
}

app.Run();
