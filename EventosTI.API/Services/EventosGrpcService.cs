using EventosTI.API.Repositories;
using EventosTI.Grpc;
using Grpc.Core;

namespace EventosTI.API.Services;

public class EventosGrpcService(IEventoRepository eventoRepo) : EventosGrpc.EventosGrpcBase
{
    public override async Task<ResumenReply> ObtenerResumen(
        ResumenRequest request, ServerCallContext context)
    {
        var eventos = (await eventoRepo.ListarAsync(null, true)).ToList();
        return new ResumenReply
        {
            EventosActivos = eventos.Count,
            TotalVacantes = eventos.Sum(e => e.Vacantes),
            TotalCategorias = eventos.Select(e => e.CategoriaTI).Distinct(StringComparer.OrdinalIgnoreCase).Count()
        };
    }

    public override async Task<EventoConsultaReply> ConsultarEvento(
        EventoConsultaRequest request, ServerCallContext context)
    {
        var ev = await eventoRepo.ObtenerAsync(request.IdEvento);
        if (ev is null)
            return new EventoConsultaReply { Encontrado = false };

        return new EventoConsultaReply
        {
            Encontrado = true,
            IdEvento = ev.IdEvento,
            TituloTema = ev.TituloTema,
            Expositor = ev.Expositor,
            LugarModalidad = ev.LugarModalidad,
            FechaHora = ev.FechaHora.ToString("dd/MM/yyyy HH:mm"),
            DuracionHoras = ev.DuracionHoras,
            CategoriaTI = ev.CategoriaTI,
            Capacidad = ev.Capacidad,
            Vacantes = ev.Vacantes,
            Activo = ev.Activo
        };
    }
}
