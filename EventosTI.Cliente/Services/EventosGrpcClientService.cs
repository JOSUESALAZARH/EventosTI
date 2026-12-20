using EventosTI.Grpc;
using Grpc.Net.Client;

namespace EventosTI.Cliente.Services;

public interface IEventosGrpcClientService
{
    Task<ResumenReply> ObtenerResumenAsync();
    Task<EventoConsultaReply> ConsultarEventoAsync(int idEvento);
}

public class EventosGrpcClientService(IConfiguration configuration) : IEventosGrpcClientService
{
    private readonly string _apiUrl = (configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7201").TrimEnd('/');

    private GrpcChannel CrearCanal()
    {
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        return GrpcChannel.ForAddress(_apiUrl, new GrpcChannelOptions { HttpHandler = handler });
    }

    public async Task<ResumenReply> ObtenerResumenAsync()
    {
        using var channel = CrearCanal();
        var client = new EventosGrpc.EventosGrpcClient(channel);
        return await client.ObtenerResumenAsync(new ResumenRequest());
    }

    public async Task<EventoConsultaReply> ConsultarEventoAsync(int idEvento)
    {
        using var channel = CrearCanal();
        var client = new EventosGrpc.EventosGrpcClient(channel);
        return await client.ConsultarEventoAsync(new EventoConsultaRequest { IdEvento = idEvento });
    }
}
