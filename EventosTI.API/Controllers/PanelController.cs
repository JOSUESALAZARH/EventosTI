using System.Security.Claims;
using EventosTI.API.DTOs;
using EventosTI.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace EventosTI.API.Controllers;

[ApiController]
[Authorize]
[Route("api/panel")]
public class PanelController(PanelService panel) : ControllerBase
{
    private int? IdUsuario()
    {
        var valor = User.FindFirst("sub")?.Value ??
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return int.TryParse(valor, out var id) ? id : null;
    }

    [HttpGet("calendario")]
    [AllowAnonymous]
    public async Task<IActionResult> Calendario(int? anio, int? mes)
    {
        var hoy = DateTime.Today;
        var a = anio ?? hoy.Year;
        var m = mes ?? hoy.Month;

        if (a < 1900 || a > 9998 || m < 1 || m > 12)
            return BadRequest(new { mensaje = "Fecha invalida." });

        return Ok(await panel.CalendarioAsync(
            new DateTime(a, m, 1)));
    }

    [HttpGet("participantes")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Participantes(string? busqueda)
    {
        return Ok(await panel.ParticipantesAsync(busqueda));
    }

    [HttpGet("participantes/{id:int}/historial")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Historial(int id)
    {
        return Ok(await panel.HistorialAsync(id));
    }

    [HttpPost("asistencia/{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Marcar(
        int id, PanelEstadoAsistenciaDTO solicitud)
    {
        try
        {
            await panel.MarcarAsync(id, solicitud.EstadoAsistencia);

            return Ok(new { mensaje = "Asistencia actualizada." });
        }
        catch (SqlException ex) when (ex.Number == 50009)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("asistencia/masiva")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> MarcarMasiva(
        PanelAsistenciaMasivaDTO solicitud)
    {
        if (solicitud.IdsInscripcion is null || solicitud.IdsInscripcion.Count == 0)
            return BadRequest(new { mensaje = "Seleccione al menos un participante." });

        var (actualizados, error) = await panel.MarcarMasivaAsync(
            solicitud.IdsInscripcion,
            solicitud.EstadoAsistencia);

        if (actualizados == 0)
            return BadRequest(new { mensaje = error ?? "No se pudo actualizar la asistencia de los participantes seleccionados." });

        return Ok(new
        {
            mensaje = $"Asistencia actualizada a {solicitud.EstadoAsistencia} para {actualizados} participante(s).",
            actualizados
        });
    }


    [HttpGet("certificados")]
    [Authorize(Roles = "Administrador,Participante")]
    public async Task<IActionResult> Certificados()
    {
        int? id = User.IsInRole("Administrador")
            ? null : IdUsuario();

        if (id is null && !User.IsInRole("Administrador"))
            return Unauthorized();

        return Ok(await panel.CertificadosAsync(id));
    }

    [HttpGet("certificados/{id:int}")]
    [Authorize(Roles = "Administrador,Participante")]
    public async Task<IActionResult> Certificado(int id)
    {
        int? usuario = User.IsInRole("Administrador")
            ? null : IdUsuario();

        if (usuario is null && !User.IsInRole("Administrador"))
            return Unauthorized();

        var certificado = await panel.CertificadoAsync(id, usuario);

        if (certificado is null)
            return NotFound(new { mensaje = "Certificado no disponible." });

        return Ok(certificado);
    }

    [HttpGet("certificados/verificar/{codigo:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> Verificar(Guid codigo)
    {
        var certificado = await panel.VerificarAsync(codigo);

        if (certificado is null)
            return NotFound(new { mensaje = "Certificado no valido." });

        return Ok(new
        {
            certificado.CodigoCertificado,
            certificado.NombreCompleto,
            certificado.TituloTema,
            certificado.TipoCertificado,
            certificado.FechaHora,
            certificado.DuracionHoras
        });
    }

    [HttpGet("usuarios")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Usuarios(string? busqueda)
    {
        return Ok(await panel.UsuariosAsync(busqueda));
    }

    [HttpPut("usuarios/{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> ActualizarUsuario(
        int id, PanelUsuarioCambioDTO solicitud)
    {
        if (IdUsuario() is not int administrador)
            return Unauthorized();

        try
        {
            await panel.ActualizarUsuarioAsync(
                id,
                administrador,
                solicitud.Rol,
                solicitud.Activo!.Value);

            return Ok(new { mensaje = "Usuario actualizado." });
        }
        catch (SqlException ex) when (ex.Number == 50011)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }
}
