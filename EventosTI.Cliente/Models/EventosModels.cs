using System.ComponentModel.DataAnnotations;

namespace EventosTI.Cliente.Models;

public class EventoModel
{
    public int IdEvento { get; set; }

    [Required, StringLength(200)]
    [Display(Name = "Título del evento")]
    public string TituloTema { get; set; } = "";

    [Required, StringLength(150)]
    public string Expositor { get; set; } = "";

    [Required, StringLength(200)]
    [Display(Name = "Lugar o modalidad")]
    public string LugarModalidad { get; set; } = "";

    [Display(Name = "Fecha y hora")]
    public DateTime FechaHora { get; set; } = DateTime.Now.AddDays(7);

    [Range(1, int.MaxValue)]
    [Display(Name = "Duración en horas")]
    public int DuracionHoras { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Categoría")]
    public string CategoriaTI { get; set; } = "";

    [Range(1, int.MaxValue)]
    public int Capacidad { get; set; }

    public int Vacantes { get; set; }
    public bool Activo { get; set; }
}

public class InscripcionModel
{
    public int IdInscripcion { get; set; }
    public int IdEvento { get; set; }
    public string TituloTema { get; set; } = "";

    [Required, RegularExpression(@"^[0-9]{8}$",
        ErrorMessage = "Ingrese un DNI de 8 dígitos.")]
    public string Dni { get; set; } = "";

    [Required, StringLength(100)]
    public string Nombres { get; set; } = "";

    [Required, StringLength(100)]
    public string Apellidos { get; set; } = "";

    [Required, EmailAddress, StringLength(150)]
    public string Correo { get; set; } = "";

    [Required, RegularExpression(@"^[0-9]{9}$",
        ErrorMessage = "Ingrese un teléfono de 9 dígitos.")]
    public string Telefono { get; set; } = "";

    [Required, StringLength(150)]
    [Display(Name = "Empresa o universidad")]
    public string EmpresaUniversidad { get; set; } = "";

    public DateTime FechaRegistro { get; set; }
    public string Estado { get; set; } = "";
}

public class ReporteModel
{
    public int TotalRegistros { get; set; }
    public int Pagina { get; set; } = 1;
    public int Cantidad { get; set; } = 10;
    public List<InscripcionModel> Datos { get; set; } = [];
    public List<EventoModel> Eventos { get; set; } = [];
    public int? IdEvento { get; set; }
    public string? Busqueda { get; set; }
    public string? Estado { get; set; }
}

public class LoginModel
{
    [Required, EmailAddress]
    public string Correo { get; set; } = "";

    [Required, DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = "";
}

public class RegistroModel
{
    [Required, StringLength(150)]
    [Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = "";

    [Required, EmailAddress, StringLength(150)]
    public string Correo { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = "";

    [Required, Compare(nameof(Password))]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmar contraseña")]
    public string ConfirmarPassword { get; set; } = "";
}

public class AuthResponseModel
{
    public string Token { get; set; } = "";
    public string NombreCompleto { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Rol { get; set; } = "";
}
