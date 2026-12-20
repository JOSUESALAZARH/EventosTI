using System.ComponentModel.DataAnnotations;

namespace EventosTI.API.DTOs;

public class InscripcionRequestDTO
{
    [Required, RegularExpression(@"^[0-9]{8}$")]
    public string Dni { get; set; } = "";

    [Required, StringLength(100)]
    public string Nombres { get; set; } = "";

    [Required, StringLength(100)]
    public string Apellidos { get; set; } = "";

    [Required, EmailAddress, StringLength(150)]
    public string Correo { get; set; } = "";

    [Required, RegularExpression(@"^[0-9]{9}$")]
    public string Telefono { get; set; } = "";

    [Required, StringLength(150)]
    public string EmpresaUniversidad { get; set; } = "";
}

public class ParticipanteDTO : InscripcionRequestDTO
{
    public int IdParticipante { get; set; }
}

public class InscripcionDTO : InscripcionRequestDTO
{
    public int IdInscripcion { get; set; }
    public int IdEvento { get; set; }
    public string TituloTema { get; set; } = "";
    public DateTime FechaRegistro { get; set; }
    public string Estado { get; set; } = "";
}

public class ResultadoInscripcionDTO
{
    public int IdInscripcion { get; set; }
    public string Mensaje { get; set; } = "";
}

public class ReporteDTO
{
    public int TotalRegistros { get; set; }
    public int Pagina { get; set; }
    public int Cantidad { get; set; }
    public List<InscripcionDTO> Datos { get; set; } = [];
}
