using System.ComponentModel.DataAnnotations;

namespace EventosTI.API.DTOs;

public class EventoDatosDTO
{
    [Required, StringLength(200)]
    public string TituloTema { get; set; } = "";

    [Required, StringLength(150)]
    public string Expositor { get; set; } = "";

    [Required, StringLength(200)]
    public string LugarModalidad { get; set; } = "";

    public DateTime FechaHora { get; set; }

    [Range(1, int.MaxValue)]
    public int DuracionHoras { get; set; }

    [Required, StringLength(100)]
    public string CategoriaTI { get; set; } = "";

    [Range(1, int.MaxValue)]
    public int Capacidad { get; set; }
}

public class EventoDTO : EventoDatosDTO
{
    public int IdEvento { get; set; }
    public int Vacantes { get; set; }
    public bool Activo { get; set; }
}
