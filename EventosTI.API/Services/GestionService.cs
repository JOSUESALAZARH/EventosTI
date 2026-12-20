using EventosTI.API.DTOs;
using EventosTI.API.Repositories;
using EventosTI.API.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace EventosTI.API.Services;

public interface IGestionService : IGestionRepository
{
}

public class GestionService(
    IGestionRepository repository,
    IHubContext<EventosHub> hub) : IGestionService
{
    public Task<DashboardDTO> DashboardAsync()
    {
        return repository.DashboardAsync();
    }

    public Task<IEnumerable<GestionInscripcionDTO>> MisInscripcionesAsync(int idUsuario)
    {
        return repository.MisInscripcionesAsync(idUsuario);
    }

    public async Task CancelarAsync(int idInscripcion, int idUsuario)
    {
        await repository.CancelarAsync(idInscripcion, idUsuario);
        await hub.Clients.All.SendAsync("VacantesActualizadas", 0);
        await hub.Clients.All.SendAsync("EventosActualizados", 0);
    }

    public Task<IEnumerable<GestionInscripcionDTO>> AsistenciaAsync(
        int idEvento, string? busqueda)
    {
        return repository.AsistenciaAsync(idEvento, busqueda);
    }

    public async Task MarcarAsync(int idInscripcion, bool asistio)
    {
        await repository.MarcarAsync(idInscripcion, asistio);
        await hub.Clients.All.SendAsync("EventosActualizados", idInscripcion);
    }

    public Task<CertificadoDTO?> CertificadoAsync(int idInscripcion, int? idUsuario)
    {
        return repository.CertificadoAsync(idInscripcion, idUsuario);
    }

    public Task<IEnumerable<GestionInscripcionDTO>> ExportarAsync(
        int? idEvento, string? busqueda, string? estado)
    {
        return repository.ExportarAsync(idEvento, busqueda, estado);
    }
}
