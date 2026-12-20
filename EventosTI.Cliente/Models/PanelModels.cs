namespace EventosTI.Cliente.Models;

public class PanelEventoModel
{
    public int IdEvento { get; set; }
    public string TituloTema { get; set; } = "";
    public string Expositor { get; set; } = "";
    public string LugarModalidad { get; set; } = "";
    public DateTime FechaHora { get; set; }
    public int DuracionHoras { get; set; }
    public string CategoriaTI { get; set; } = "";
    public int Capacidad { get; set; }
    public int Vacantes { get; set; }
    public bool Activo { get; set; }
}

public class PanelParticipanteModel
{
    public int IdParticipante { get; set; }
    public string Dni { get; set; } = "";
    public string Nombres { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string Correo { get; set; } = "";
    public string? Telefono { get; set; }
    public string? EmpresaUniversidad { get; set; }
    public int Inscripciones { get; set; }
    public int Presentes { get; set; }
    public int Faltas { get; set; }
}

public class PanelHistorialModel
{
    public int IdInscripcion { get; set; }
    public int IdEvento { get; set; }
    public string TituloTema { get; set; } = "";
    public DateTime FechaHora { get; set; }
    public DateTime FechaRegistro { get; set; }
    public string Estado { get; set; } = "";
    public string EstadoAsistencia { get; set; } = "";
}

public class PanelCertificadoModel
{
    public int IdInscripcion { get; set; }
    public Guid CodigoCertificado { get; set; }
    public string NombreCompleto { get; set; } = "";
    public string TituloTema { get; set; } = "";
    public string Expositor { get; set; } = "";
    public DateTime FechaHora { get; set; }
    public int DuracionHoras { get; set; }
    public DateTime? FechaAsistencia { get; set; }
    public string TipoCertificado { get; set; } = "CAPACITACIÓN";
}

public class PanelUsuarioModel
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Rol { get; set; } = "";
    public bool Activo { get; set; }
}

public class PanelCalendarioModel
{
    public DateTime Mes { get; set; }

    public List<PanelEventoModel> Eventos { get; set; } = [];
}

public class PanelHistorialPaginaModel
{
    public PanelParticipanteModel Participante { get; set; } = new();

    public List<PanelHistorialModel> Historial { get; set; } = [];
}
