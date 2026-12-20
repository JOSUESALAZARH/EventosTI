using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
using EventosTI.API.DTOs;

namespace EventosTI.API.Repositories;

public interface IUsuarioRepository
{
    Task<UsuarioDTO?> ObtenerAsync(string correo);
    Task<int> RegistrarAsync(UsuarioDTO usuario);
}

public class UsuarioRepository(IConfiguration configuration) : IUsuarioRepository
{
    private SqlConnection CrearConexion()
    {
        return new SqlConnection(
            configuration.GetConnectionString("DefaultConnection"));
    }

    public async Task<UsuarioDTO?> ObtenerAsync(string correo)
    {
        using var connection = CrearConexion();

        return await connection.QueryFirstOrDefaultAsync<UsuarioDTO>(
            "sp_ObtenerUsuarioPorCorreo",
            new { Correo = correo },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<int> RegistrarAsync(UsuarioDTO usuario)
    {
        using var connection = CrearConexion();

        return await connection.QuerySingleAsync<int>(
            "sp_RegistrarUsuario",
            new
            {
                usuario.NombreCompleto,
                usuario.Correo,
                usuario.PasswordHash,
                usuario.Rol
            },
            commandType: CommandType.StoredProcedure);
    }
}
