using Microsoft.Data.SqlClient;
using EventosTI.API.DTOs;
using EventosTI.API.Hubs;
using EventosTI.API.Repositories;
using Microsoft.AspNetCore.SignalR;

namespace EventosTI.API.Services;

public class PanelService(
    IPanelRepository repositorio,
    IHubContext<EventosHub> hub)
{
    public Task<List<PanelEventoDTO>> CalendarioAsync(DateTime inicio)
    {
        return repositorio.CalendarioAsync(
            inicio, inicio.AddMonths(1), false);
    }

    public Task<List<PanelParticipanteDTO>> ParticipantesAsync(string? busqueda)
    {
        return repositorio.ParticipantesAsync(busqueda);
    }

    public Task<List<PanelHistorialDTO>> HistorialAsync(int id)
    {
        return repositorio.HistorialAsync(id);
    }

    public Task<List<PanelCertificadoDTO>> CertificadosAsync(int? idUsuario)
    {
        return repositorio.CertificadosAsync(idUsuario);
    }

    public async Task<PanelCertificadoDTO?> CertificadoAsync(int id, int? idUsuario)
    {
        var certificados = await repositorio.CertificadosAsync(idUsuario, id);
        return certificados.SingleOrDefault();
    }

    public async Task<PanelCertificadoDTO?> VerificarAsync(Guid codigo)
    {
        var certificados = await repositorio.CertificadosAsync(codigo: codigo);
        return certificados.SingleOrDefault();
    }

    public Task<List<PanelUsuarioDTO>> UsuariosAsync(string? busqueda)
    {
        return repositorio.UsuariosAsync(busqueda);
    }

    public Task<PanelUsuarioDTO?> UsuarioAsync(int id)
    {
        return repositorio.UsuarioAsync(id);
    }

    public async Task MarcarAsync(int id, string estado)
    {
        await repositorio.MarcarAsync(id, estado);
        await hub.Clients.All.SendAsync("EventosActualizados", id);
    }

    public async Task ActualizarUsuarioAsync(int id, int administrador, string rol, bool activo)
    {
        await repositorio.ActualizarUsuarioAsync(id, administrador, rol, activo);
        await hub.Clients.All.SendAsync("EventosActualizados", id);
    }

    public async Task<(int Actualizados, string? Error)> MarcarMasivaAsync(
        IEnumerable<int> idsInscripcion, string estado)
    {
        var ids = idsInscripcion.Distinct().Where(id => id > 0).ToList();
        var actualizados = 0;
        string? ultimoError = null;

        foreach (var id in ids)
        {
            try
            {
                await repositorio.MarcarAsync(id, estado);
                actualizados++;
            }
            catch (SqlException ex) when (ex.Number == 50009)
            {
                ultimoError = ex.Message;
            }
        }

        if (actualizados > 0)
            await hub.Clients.All.SendAsync("EventosActualizados", 0);

        return (actualizados, ultimoError);
    }
}
