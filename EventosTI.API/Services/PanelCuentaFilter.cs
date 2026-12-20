using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace EventosTI.API.Services;

public class PanelCuentaFilter(PanelService panel) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var usuario = context.HttpContext.User;

        if (usuario.Identity?.IsAuthenticated != true ||
            context.HttpContext.GetEndpoint()?
                .Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            await next();
            return;
        }

        var identificador =
            usuario.FindFirst("sub")?.Value ??
            usuario.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(identificador, out var id))
        {
            context.Result = new UnauthorizedObjectResult(
                new { mensaje = "Identidad no valida." });

            return;
        }

        var cuenta = await panel.UsuarioAsync(id);

        if (cuenta is null || !cuenta.Activo ||
            !usuario.IsInRole(cuenta.Rol))
        {
            context.Result = new UnauthorizedObjectResult(
                new
                {
                    mensaje = "Cuenta desactivada o modificada. Inicie sesion nuevamente."
                });

            return;
        }

        await next();
    }
}
