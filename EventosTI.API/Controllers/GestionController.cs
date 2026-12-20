using EventosTI.API.DTOs;
using EventosTI.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosTI.API.Controllers;

[ApiController]
[Authorize]
[Route("api/gestion")]
public class GestionController(IGestionService service) : ControllerBase
{
    private int? IdUsuario()
    {
        return int.TryParse(User.FindFirst("sub")?.Value, out var id)
            ? id : null;
    }

    [Authorize(Roles = "Administrador")]
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        return Ok(await service.DashboardAsync());
    }

    [Authorize(Roles = "Participante")]
    [HttpGet("mis-inscripciones")]
    public async Task<IActionResult> MisInscripciones()
    {
        var id = IdUsuario();

        if (id == null)
            return Unauthorized();

        return Ok(await service.MisInscripcionesAsync(id.Value));
    }

    [Authorize(Roles = "Participante")]
    [HttpDelete("mis-inscripciones/{id:int}")]
    public async Task<IActionResult> Cancelar(int id)
    {
        var usuario = IdUsuario();

        if (usuario == null)
            return Unauthorized();

        await service.CancelarAsync(id, usuario.Value);

        return Ok(new { mensaje = "Inscripción cancelada correctamente." });
    }

    [Authorize(Roles = "Administrador")]
    [HttpGet("asistencia/{idEvento:int}")]
    public async Task<IActionResult> Asistencia(int idEvento, string? busqueda)
    {
        return Ok(await service.AsistenciaAsync(idEvento, busqueda));
    }

    [Authorize(Roles = "Administrador")]
    [HttpPost("asistencia/{id:int}")]
    public async Task<IActionResult> Marcar(int id, AsistenciaRequestDTO datos)
    {
        await service.MarcarAsync(id, datos.Asistio);

        return Ok(new { mensaje = "Asistencia actualizada correctamente." });
    }

    [Authorize(Roles = "Administrador,Participante")]
    [HttpGet("certificado/{id:int}")]
    public async Task<IActionResult> Certificado(int id)
    {
        var usuario = IdUsuario();

        if (usuario == null)
            return Unauthorized();

        var certificado = await service.CertificadoAsync(
            id, User.IsInRole("Administrador") ? null : usuario);

        if (certificado == null)
            return NotFound(new { mensaje = "Certificado no disponible." });

        return Ok(certificado);
    }

    [Authorize(Roles = "Administrador")]
    [HttpGet("exportar")]
    public async Task<IActionResult> Exportar(
        int? idEvento = null, string? busqueda = null, string? estado = null)
    {
        return Ok(await service.ExportarAsync(idEvento, busqueda, estado));
    }
}
