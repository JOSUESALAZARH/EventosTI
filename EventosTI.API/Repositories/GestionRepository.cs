using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
using EventosTI.API.DTOs;

namespace EventosTI.API.Repositories;

public interface IGestionRepository
{
    Task<DashboardDTO> DashboardAsync();
    Task<IEnumerable<GestionInscripcionDTO>> MisInscripcionesAsync(int idUsuario);
    Task CancelarAsync(int idInscripcion, int idUsuario);
    Task<IEnumerable<GestionInscripcionDTO>> AsistenciaAsync(int idEvento, string? busqueda);
    Task MarcarAsync(int idInscripcion, bool asistio);
    Task<CertificadoDTO?> CertificadoAsync(int idInscripcion, int? idUsuario);
    Task<IEnumerable<GestionInscripcionDTO>> ExportarAsync(int? idEvento, string? busqueda, string? estado);
}

public class GestionRepository(IConfiguration configuration) : IGestionRepository
{
    private SqlConnection CrearConexion()
    {
        return new SqlConnection(
            configuration.GetConnectionString("DefaultConnection"));
    }

    public async Task<DashboardDTO> DashboardAsync()
    {
        using var cn = CrearConexion();

        using var resultado = await cn.QueryMultipleAsync(
            "sp_DashboardEventos",
            commandType: CommandType.StoredProcedure);

        var dashboard = await resultado.ReadSingleAsync<DashboardDTO>();

        dashboard.Eventos = (await resultado
            .ReadAsync<IndicadorEventoDTO>()).ToList();

        return dashboard;
    }

    public async Task<IEnumerable<GestionInscripcionDTO>> MisInscripcionesAsync(int idUsuario)
    {
        using var cn = CrearConexion();

        return await cn.QueryAsync<GestionInscripcionDTO>(
            "sp_MisInscripciones",
            new { IdUsuario = idUsuario },
            commandType: CommandType.StoredProcedure);
    }

    public async Task CancelarAsync(int idInscripcion, int idUsuario)
    {
        using var cn = CrearConexion();

        await cn.ExecuteAsync(
            "sp_CancelarMiInscripcion",
            new { IdInscripcion = idInscripcion, IdUsuario = idUsuario },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<IEnumerable<GestionInscripcionDTO>> AsistenciaAsync(
        int idEvento, string? busqueda)
    {
        using var cn = CrearConexion();

        return await cn.QueryAsync<GestionInscripcionDTO>(
            "sp_ListarAsistencia",
            new { IdEvento = idEvento, Busqueda = busqueda },
            commandType: CommandType.StoredProcedure);
    }

    public async Task MarcarAsync(int idInscripcion, bool asistio)
    {
        using var cn = CrearConexion();

        await cn.ExecuteAsync(
            "sp_MarcarAsistencia",
            new { IdInscripcion = idInscripcion, Asistio = asistio },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<CertificadoDTO?> CertificadoAsync(int idInscripcion, int? idUsuario)
    {
        using var cn = CrearConexion();

        return await cn.QueryFirstOrDefaultAsync<CertificadoDTO>(
            "sp_ObtenerCertificado",
            new { IdInscripcion = idInscripcion, IdUsuario = idUsuario },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<IEnumerable<GestionInscripcionDTO>> ExportarAsync(
        int? idEvento, string? busqueda, string? estado)
    {
        using var cn = CrearConexion();

        return await cn.QueryAsync<GestionInscripcionDTO>(
            "sp_ExportarInscripciones",
            new { IdEvento = idEvento, Busqueda = busqueda, Estado = estado },
            commandType: CommandType.StoredProcedure);
    }
}
