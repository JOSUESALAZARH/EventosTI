using EventosTI.API.DTOs;
using EventosTI.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventosTI.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService service) : ControllerBase
{
    [HttpPost("registro")]
    public async Task<IActionResult> Registrar(RegistroUsuarioDTO datos)
    {
        var id = await service.RegistrarAsync(datos);

        return Ok(new
        {
            idUsuario = id,
            mensaje = "Usuario registrado correctamente."
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDTO datos)
    {
        var resultado = await service.LoginAsync(datos);

        if (resultado == null)
            return Unauthorized(new
            {
                mensaje = "Correo o contraseña incorrectos."
            });

        return Ok(resultado);
    }
}
