using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
using EventosTI.API.DTOs;

namespace EventosTI.API.Repositories;

public interface IEventoRepository
{
    Task<IEnumerable<EventoDTO>> ListarAsync(string? busqueda, bool soloActivos);
    Task<EventoDTO?> ObtenerAsync(int id);
    Task<int> RegistrarAsync(EventoDatosDTO evento);
    Task ActualizarAsync(int id, EventoDatosDTO evento);
    Task EliminarAsync(int id);
    Task<ResultadoInscripcionDTO> InscribirAsync(int id, InscripcionRequestDTO participante);
    Task CancelarAsync(int id);
    Task<IEnumerable<ParticipanteDTO>> ListarParticipantesAsync();
    Task<ReporteDTO> ReporteAsync(int? idEvento, string? busqueda, string? estado, int pagina, int cantidad);
}

public class EventoRepository(IConfiguration configuration) : IEventoRepository
{
    private SqlConnection CrearConexion()
    {
        return new SqlConnection(
            configuration.GetConnectionString("DefaultConnection"));
    }

    public async Task<IEnumerable<EventoDTO>> ListarAsync(string? busqueda, bool soloActivos)
    {
        using var connection = CrearConexion();

        return await connection.QueryAsync<EventoDTO>(
            "sp_ListarEventos",
            new { Busqueda = busqueda, SoloActivos = soloActivos },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<EventoDTO?> ObtenerAsync(int id)
    {
        using var connection = CrearConexion();

        return await connection.QueryFirstOrDefaultAsync<EventoDTO>(
            "sp_ObtenerEvento",
            new { IdEvento = id },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<int> RegistrarAsync(EventoDatosDTO evento)
    {
        using var connection = CrearConexion();

        return await connection.QuerySingleAsync<int>(
            "sp_RegistrarEvento",
            evento,
            commandType: CommandType.StoredProcedure);
    }

    public async Task ActualizarAsync(int id, EventoDatosDTO evento)
    {
        using var connection = CrearConexion();

        var parametros = new DynamicParameters(evento);
        parametros.Add("IdEvento", id);

        await connection.ExecuteAsync(
            "sp_ActualizarEvento",
            parametros,
            commandType: CommandType.StoredProcedure);
    }

    public async Task EliminarAsync(int id)
    {
        using var connection = CrearConexion();

        await connection.ExecuteAsync(
            "sp_EliminarEvento",
            new { IdEvento = id },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<ResultadoInscripcionDTO> InscribirAsync(
        int id, InscripcionRequestDTO participante)
    {
        using var connection = CrearConexion();

        var parametros = new DynamicParameters(participante);
        parametros.Add("IdEvento", id);

        return await connection.QuerySingleAsync<ResultadoInscripcionDTO>(
            "sp_RegistrarInscripcion",
            parametros,
            commandType: CommandType.StoredProcedure);
    }

    public async Task CancelarAsync(int id)
    {
        using var connection = CrearConexion();

        await connection.ExecuteAsync(
            "sp_CancelarInscripcion",
            new { IdInscripcion = id },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<IEnumerable<ParticipanteDTO>> ListarParticipantesAsync()
    {
        using var connection = CrearConexion();

        return await connection.QueryAsync<ParticipanteDTO>(
            "sp_ListarParticipantes",
            commandType: CommandType.StoredProcedure);
    }

    public async Task<ReporteDTO> ReporteAsync(
        int? idEvento, string? busqueda, string? estado, int pagina, int cantidad)
    {
        using var connection = CrearConexion();

        using var resultado = await connection.QueryMultipleAsync(
            "sp_ReporteInscripciones",
            new
            {
                IdEvento = idEvento,
                Busqueda = busqueda,
                Estado = estado,
                Pagina = pagina,
                Cantidad = cantidad
            },
            commandType: CommandType.StoredProcedure);

        return new ReporteDTO
        {
            TotalRegistros = await resultado.ReadSingleAsync<int>(),
            Pagina = pagina,
            Cantidad = cantidad,
            Datos = (await resultado.ReadAsync<InscripcionDTO>()).ToList()
        };
    }
}
