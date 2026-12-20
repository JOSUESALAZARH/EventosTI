using System.ComponentModel.DataAnnotations;

namespace EventosTI.API.DTOs;

public class UsuarioDTO
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = "";
    public string Correo { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Rol { get; set; } = "";
    public bool Activo { get; set; }
}

public class RegistroUsuarioDTO
{
    [Required, StringLength(150)]
    public string NombreCompleto { get; set; } = "";

    [Required, EmailAddress, StringLength(150)]
    public string Correo { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = "";
}

public class LoginDTO
{
    [Required, EmailAddress, StringLength(150)]
    public string Correo { get; set; } = "";

    [Required, StringLength(100)]
    public string Password { get; set; } = "";
}

public class AuthResponseDTO
{
    public string Token { get; set; } = "";
    public string NombreCompleto { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Rol { get; set; } = "";
}
