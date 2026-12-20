using EventosTI.API.DTOs;
using EventosTI.API.Hubs;
using EventosTI.API.Repositories;
using Microsoft.AspNetCore.SignalR;

namespace EventosTI.API.Services;

public interface IEventoService : IEventoRepository
{
}

public class EventoService(
    IEventoRepository repository,
    IHubContext<EventosHub> hub) : IEventoService
{
    public Task<IEnumerable<EventoDTO>> ListarAsync(string? busqueda, bool soloActivos)
    {
        return repository.ListarAsync(busqueda, soloActivos);
    }

    public Task<EventoDTO?> ObtenerAsync(int id)
    {
        return repository.ObtenerAsync(id);
    }

    public async Task<int> RegistrarAsync(EventoDatosDTO evento)
    {
        ValidarEvento(evento);

        var id = await repository.RegistrarAsync(evento);
        await NotificarAsync(id);

        return id;
    }

    public async Task ActualizarAsync(int id, EventoDatosDTO evento)
    {
        ValidarEvento(evento);

        await repository.ActualizarAsync(id, evento);
        await NotificarAsync(id);
    }

    public async Task EliminarAsync(int id)
    {
        await repository.EliminarAsync(id);
        await NotificarAsync(id);
    }

    public async Task<ResultadoInscripcionDTO> InscribirAsync(
        int id, InscripcionRequestDTO participante)
    {
        var resultado = await repository.InscribirAsync(id, participante);
        await NotificarAsync(id);

        return resultado;
    }

    public async Task CancelarAsync(int id)
    {
        await repository.CancelarAsync(id);
        await NotificarAsync(0);
    }

    public Task<IEnumerable<ParticipanteDTO>> ListarParticipantesAsync()
    {
        return repository.ListarParticipantesAsync();
    }

    public Task<ReporteDTO> ReporteAsync(
        int? idEvento, string? busqueda, string? estado, int pagina, int cantidad)
    {
        return repository.ReporteAsync(idEvento, busqueda, estado, pagina, cantidad);
    }

    private static void ValidarEvento(EventoDatosDTO evento)
    {
        if (evento.FechaHora <= DateTime.Now)
            throw new ArgumentException("La fecha del evento debe ser futura.");
    }

    private Task NotificarAsync(int id)
    {
        return Task.WhenAll(hub.Clients.All.SendAsync("VacantesActualizadas", id), hub.Clients.All.SendAsync("EventosActualizados", id));
    }
}
