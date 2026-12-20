using EventosTI.API.DTOs;
using EventosTI.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosTI.API.Controllers;

[ApiController]
[Route("api/eventos")]
public class EventosController(IEventoService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(
        string? busqueda = null, bool soloActivos = true)
    {
        if (!User.IsInRole("Administrador"))
            soloActivos = true;

        return Ok(await service.ListarAsync(busqueda, soloActivos));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Obtener(int id)
    {
        var evento = await service.ObtenerAsync(id);

        if (evento == null)
            return NotFound(new { mensaje = "Evento no encontrado." });

        if (!evento.Activo && !User.IsInRole("Administrador"))
            return NotFound();

        return Ok(evento);
    }

    [Authorize(Roles = "Administrador")]
    [HttpPost]
    public async Task<IActionResult> Registrar(EventoDatosDTO evento)
    {
        var id = await service.RegistrarAsync(evento);

        return CreatedAtAction(nameof(Obtener), new { id },
            new { idEvento = id, mensaje = "Evento registrado correctamente." });
    }

    [Authorize(Roles = "Administrador")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, EventoDatosDTO evento)
    {
        await service.ActualizarAsync(id, evento);

        return Ok(new { mensaje = "Evento actualizado correctamente." });
    }

    [Authorize(Roles = "Administrador")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        await service.EliminarAsync(id);

        return Ok(new { mensaje = "Evento eliminado correctamente." });
    }

    [Authorize(Roles = "Participante,Administrador")]
    [HttpPost("{id:int}/inscripciones")]
    public async Task<IActionResult> Inscribir(
        int id, InscripcionRequestDTO participante)
    {
        if (User.IsInRole("Participante"))
        {
            var correo = User.FindFirst("email")?.Value;

            if (!string.Equals(correo, participante.Correo,
                StringComparison.OrdinalIgnoreCase))
                return BadRequest(new
                {
                    mensaje = "Utiliza el correo de tu cuenta."
                });
        }

        return Ok(await service.InscribirAsync(id, participante));
    }

    [Authorize(Roles = "Administrador")]
    [HttpDelete("inscripciones/{id:int}")]
    public async Task<IActionResult> Cancelar(int id)
    {
        await service.CancelarAsync(id);

        return Ok(new { mensaje = "Inscripcion cancelada correctamente." });
    }

    [Authorize(Roles = "Administrador")]
    [HttpGet("participantes")]
    public async Task<IActionResult> ListarParticipantes()
    {
        return Ok(await service.ListarParticipantesAsync());
    }

    [Authorize(Roles = "Administrador")]
    [HttpGet("inscripciones/reporte")]
    public async Task<IActionResult> Reporte(
        int? idEvento = null,
        string? busqueda = null,
        string? estado = null,
        int pagina = 1,
        int cantidad = 10)
    {
        return Ok(await service.ReporteAsync(
            idEvento, busqueda, estado, pagina, cantidad));
    }
}
