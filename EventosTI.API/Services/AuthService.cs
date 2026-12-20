using EventosTI.API.DTOs;
using EventosTI.API.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace EventosTI.API.Services;

public interface IAuthService
{
    Task<int> RegistrarAsync(RegistroUsuarioDTO datos);
    Task<AuthResponseDTO?> LoginAsync(LoginDTO datos);
    Task InicializarAdministradorAsync();
}

public class AuthService(
    IUsuarioRepository repository,
    IPasswordHasher<UsuarioDTO> hasher,
    IConfiguration configuration) : IAuthService
{
    public async Task<int> RegistrarAsync(RegistroUsuarioDTO datos)
    {
        var usuario = new UsuarioDTO
        {
            NombreCompleto = datos.NombreCompleto.Trim(),
            Correo = datos.Correo.Trim().ToLowerInvariant(),
            Rol = "Participante",
            Activo = true
        };

        usuario.PasswordHash = hasher.HashPassword(usuario, datos.Password);

        return await repository.RegistrarAsync(usuario);
    }

    public async Task<AuthResponseDTO?> LoginAsync(LoginDTO datos)
    {
        var usuario = await repository.ObtenerAsync(
            datos.Correo.Trim().ToLowerInvariant());

        if (usuario == null)
            return null;

        var resultado = hasher.VerifyHashedPassword(
            usuario, usuario.PasswordHash, datos.Password);

        if (resultado == PasswordVerificationResult.Failed)
            return null;

        var claims = new[]
        {
            new Claim("sub", usuario.IdUsuario.ToString()),
            new Claim("name", usuario.NombreCompleto),
            new Claim("email", usuario.Correo),
            new Claim("role", usuario.Rol)
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!));

        var credenciales = new SigningCredentials(
            key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credenciales);

        return new AuthResponseDTO
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            NombreCompleto = usuario.NombreCompleto,
            Correo = usuario.Correo,
            Rol = usuario.Rol
        };
    }

    public async Task InicializarAdministradorAsync()
    {
        var correo = configuration["Admin:Email"]!;
        var password = configuration["Admin:Password"]!;

        if (await repository.ObtenerAsync(correo) != null)
            return;

        var usuario = new UsuarioDTO
        {
            NombreCompleto = "Administrador EventosTI",
            Correo = correo,
            Rol = "Administrador",
            Activo = true
        };

        usuario.PasswordHash = hasher.HashPassword(usuario, password);

        await repository.RegistrarAsync(usuario);
    }
}
