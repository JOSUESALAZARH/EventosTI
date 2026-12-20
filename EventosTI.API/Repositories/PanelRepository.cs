using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using EventosTI.API.DTOs;

namespace EventosTI.API.Repositories;

public interface IPanelRepository
{
    Task<List<PanelEventoDTO>> CalendarioAsync(
        DateTime inicio, DateTime fin, bool incluirInactivos);

    Task<List<PanelParticipanteDTO>> ParticipantesAsync(string? busqueda);

    Task<List<PanelHistorialDTO>> HistorialAsync(int idParticipante);

    Task<List<PanelCertificadoDTO>> CertificadosAsync(
        int? idUsuario = null,
        int? idInscripcion = null,
        Guid? codigo = null);

    Task<List<PanelUsuarioDTO>> UsuariosAsync(string? busqueda);

    Task<PanelUsuarioDTO?> UsuarioAsync(int idUsuario);

    Task MarcarAsync(int idInscripcion, string estadoAsistencia);

    Task ActualizarUsuarioAsync(
        int idUsuario, int idAdministrador,
        string rol, bool activo);
}

public class PanelRepository(IConfiguration config) : IPanelRepository
{
    private SqlConnection Conexion()
    {
        var cadena = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("No se encontro DefaultConnection.");

        return new SqlConnection(cadena);
    }

    private async Task<List<T>> ListarAsync<T>(
        string procedimiento, object parametros)
    {
        await using var conexion = Conexion();

        var datos = await conexion.QueryAsync<T>(
            procedimiento,
            parametros,
            commandType: CommandType.StoredProcedure);

        return datos.ToList();
    }

    private async Task EjecutarAsync(
        string procedimiento, object parametros)
    {
        await using var conexion = Conexion();

        await conexion.ExecuteAsync(
            procedimiento,
            parametros,
            commandType: CommandType.StoredProcedure);
    }

    public Task<List<PanelEventoDTO>> CalendarioAsync(
        DateTime inicio, DateTime fin, bool incluirInactivos)
    {
        return ListarAsync<PanelEventoDTO>(
            "sp_PanelCalendario",
            new
            {
                Inicio = inicio,
                Fin = fin,
                IncluirInactivos = incluirInactivos
            });
    }

    public Task<List<PanelParticipanteDTO>> ParticipantesAsync(
        string? busqueda)
    {
        return ListarAsync<PanelParticipanteDTO>(
            "sp_PanelParticipantes",
            new { Busqueda = busqueda });
    }

    public Task<List<PanelHistorialDTO>> HistorialAsync(int idParticipante)
    {
        return ListarAsync<PanelHistorialDTO>(
            "sp_PanelHistorial",
            new { IdParticipante = idParticipante });
    }

    public Task<List<PanelCertificadoDTO>> CertificadosAsync(
        int? idUsuario = null,
        int? idInscripcion = null,
        Guid? codigo = null)
    {
        return ListarAsync<PanelCertificadoDTO>(
            "sp_PanelCertificados",
            new
            {
                IdUsuario = idUsuario,
                IdInscripcion = idInscripcion,
                Codigo = codigo
            });
    }

    public Task<List<PanelUsuarioDTO>> UsuariosAsync(string? busqueda)
    {
        return ListarAsync<PanelUsuarioDTO>(
            "sp_PanelUsuarios",
            new { Busqueda = busqueda });
    }

    public async Task<PanelUsuarioDTO?> UsuarioAsync(int idUsuario)
    {
        var usuarios = await ListarAsync<PanelUsuarioDTO>(
            "sp_PanelUsuario",
            new { IdUsuario = idUsuario });

        return usuarios.SingleOrDefault();
    }

    public Task MarcarAsync(int idInscripcion, string estadoAsistencia)
    {
        return EjecutarAsync(
            "sp_MarcarAsistencia",
            new
            {
                IdInscripcion = idInscripcion,
                EstadoAsistencia = estadoAsistencia
            });
    }

    public Task ActualizarUsuarioAsync(
        int idUsuario, int idAdministrador,
        string rol, bool activo)
    {
        return EjecutarAsync(
            "sp_PanelActualizarUsuario",
            new
            {
                IdUsuario = idUsuario,
                IdAdministrador = idAdministrador,
                Rol = rol,
                Activo = activo
            });
    }
}
