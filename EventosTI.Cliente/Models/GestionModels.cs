namespace EventosTI.Cliente.Models;

public class GestionInscripcionModel : InscripcionModel
{
    public string Expositor { get; set; } = "";
    public string LugarModalidad { get; set; } = "";
    public DateTime FechaHora { get; set; }
    public int DuracionHoras { get; set; }
    public bool Asistio { get; set; }
    public DateTime? FechaAsistencia { get; set; }
    public string EstadoAsistencia { get; set; } = "Pendiente";
}

public class IndicadorEventoModel
{
    public int IdEvento { get; set; }
    public string TituloTema { get; set; } = "";
    public int Capacidad { get; set; }
    public int Vacantes { get; set; }
    public int Confirmadas { get; set; }
    public int Asistencias { get; set; }
    public int Faltas { get; set; }
    public int Pendientes { get; set; }
}

public class DashboardModel
{
    public int EventosActivos { get; set; }
    public int TotalParticipantes { get; set; }
    public int InscripcionesConfirmadas { get; set; }
    public int InscripcionesCanceladas { get; set; }
    public int TotalAsistencias { get; set; }
    public int TotalFaltas { get; set; }
    public int TotalPendientes { get; set; }
    public int VacantesDisponibles { get; set; }

    public List<IndicadorEventoModel> Eventos { get; set; } = [];
}

public class AsistenciaPaginaModel
{
    public int? IdEvento { get; set; }
    public string? Busqueda { get; set; }

    public List<EventoModel> Eventos { get; set; } = [];

    public List<GestionInscripcionModel> Participantes { get; set; } = [];
}

public class CertificadoModel
{
    public int IdInscripcion { get; set; }
    public string NombreCompleto { get; set; } = "";
    public string TituloTema { get; set; } = "";
    public string Expositor { get; set; } = "";
    public DateTime FechaHora { get; set; }
    public int DuracionHoras { get; set; }
    public DateTime? FechaAsistencia { get; set; }
}
