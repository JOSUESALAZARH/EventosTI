using System.Text;
using EventosTI.Cliente.Models;
using EventosTI.Cliente.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosTI.Cliente.Controllers;

[Authorize]
public class GestionController(IApiService api) : Controller
{
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Dashboard()
    {
        var modelo = await api.GetAsync<DashboardModel>(
            "api/gestion/dashboard");

        return View(modelo);
    }

    [Authorize(Roles = "Participante")]
    public async Task<IActionResult> MisInscripciones()
    {
        var datos = await api.GetAsync<List<GestionInscripcionModel>>(
            "api/gestion/mis-inscripciones");

        return View(datos);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Participante")]
    public async Task<IActionResult> CancelarMiInscripcion(int id)
    {
        try
        {
            await api.EnviarAsync<object>(
                HttpMethod.Delete,
                $"api/gestion/mis-inscripciones/{id}",
                null);

            TempData["Mensaje"] = "Inscripcion cancelada correctamente.";
        }
        catch (HttpRequestException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(MisInscripciones));
    }

    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Asistencia(
        int? idEvento, string? busqueda)
    {
        var eventos = await api.GetAsync<List<EventoModel>>(
            "api/eventos");

        idEvento ??= eventos.FirstOrDefault()?.IdEvento;

        var modelo = new AsistenciaPaginaModel
        {
            IdEvento = idEvento,
            Eventos = eventos,
            Busqueda = busqueda
        };

        if (idEvento.HasValue)
        {
            modelo.Participantes =
                await api.GetAsync<List<GestionInscripcionModel>>(
                    $"api/gestion/asistencia/{idEvento}" +
                    $"?busqueda={Uri.EscapeDataString(busqueda ?? "")}");
        }

        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> MarcarAsistencia(
        int id, int idEvento,
        string estadoAsistencia, string? busqueda)
    {
        try
        {
            await api.EnviarAsync<object>(
                HttpMethod.Post,
                $"api/panel/asistencia/{id}",
                new { EstadoAsistencia = estadoAsistencia });

            TempData["Mensaje"] = "Asistencia actualizada correctamente.";
        }
        catch (HttpRequestException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Asistencia),
            new { idEvento, busqueda });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> MarcarAsistenciaMasiva(
        int idEvento,
        List<int>? idsInscripcion,
        string estadoAsistencia,
        string? busqueda)
    {
        if (idsInscripcion is null || idsInscripcion.Count == 0)
        {
            TempData["Error"] = "Seleccione al menos un participante para aplicar asistencia masiva.";
            return RedirectToAction(nameof(Asistencia), new { idEvento, busqueda });
        }

        try
        {
            await api.EnviarAsync<object>(
                HttpMethod.Post,
                "api/panel/asistencia/masiva",
                new
                {
                    IdsInscripcion = idsInscripcion,
                    EstadoAsistencia = estadoAsistencia
                });

            TempData["Mensaje"] =
                $"Asistencia masiva ({estadoAsistencia}) aplicada a {idsInscripcion.Count} participante(s).";
        }
        catch (HttpRequestException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Asistencia),
            new { idEvento, busqueda });
    }


    [Authorize(Roles = "Administrador,Participante")]
    public IActionResult Certificado(int id)
    {
        return RedirectToAction(
            "DescargarCertificado",
            "Panel",
            new { id });
    }

    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Exportar(
        int? idEvento, string? busqueda, string? estado)
    {
        var ruta = "api/gestion/exportar?" +
            $"idEvento={idEvento}&" +
            $"busqueda={Uri.EscapeDataString(busqueda ?? "")}&" +
            $"estado={Uri.EscapeDataString(estado ?? "")}";

        var datos = await api.GetAsync<List<GestionInscripcionModel>>(
            ruta);

        var csv = new StringBuilder();

        csv.AppendLine(
            "IdInscripcion;Evento;DNI;Nombres;Apellidos;" +
            "Correo;Telefono;EmpresaUniversidad;FechaRegistro;" +
            "Estado;EstadoAsistencia");

        foreach (var item in datos)
        {
            csv.AppendLine(string.Join(";",
                Campo(item.IdInscripcion.ToString()),
                Campo(item.TituloTema),
                Campo(item.Dni),
                Campo(item.Nombres),
                Campo(item.Apellidos),
                Campo(item.Correo),
                Campo(item.Telefono),
                Campo(item.EmpresaUniversidad),
                Campo(item.FechaRegistro.ToString("dd/MM/yyyy HH:mm")),
                Campo(item.Estado),
                Campo(item.EstadoAsistencia)));
        }

        var codificacion = new UTF8Encoding(true);

        var archivo = codificacion.GetPreamble()
            .Concat(codificacion.GetBytes(csv.ToString()))
            .ToArray();

        return File(
            archivo,
            "text/csv; charset=utf-8",
            $"Inscripciones-{DateTime.Now:yyyyMMdd}.csv");
    }

    private static string Campo(string? valor)
    {
        valor = (valor ?? "").Replace("\r", " ").Replace("\n", " ");

        if (valor.Length > 0 &&
            "=+-@\t".Contains(valor.TrimStart().FirstOrDefault()))
            valor = "'" + valor;

        return "\"" + valor.Replace("\"", "\"\"") + "\"";
    }
}
