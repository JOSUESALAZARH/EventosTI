using EventosTI.Cliente.Models;
using EventosTI.Cliente.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosTI.Cliente.Controllers;

public class EventosController(IApiService api, IEventosGrpcClientService grpc) : Controller
{
    public async Task<IActionResult> Index(string? busqueda)
    {
        ViewBag.Busqueda = busqueda;

        var eventos = await api.GetAsync<List<EventoModel>>(
            $"api/eventos?busqueda={Uri.EscapeDataString(busqueda ?? "")}");

        try
        {
            var resumen = await grpc.ObtenerResumenAsync();
            ViewBag.GrpcEventos = resumen.EventosActivos;
            ViewBag.GrpcVacantes = resumen.TotalVacantes;
            ViewBag.GrpcCategorias = resumen.TotalCategorias;
        }
        catch { }

        return View(eventos);
    }

    [HttpGet]
    public async Task<IActionResult> Datos(string? busqueda)
    {
        var eventos = await api.GetAsync<List<EventoModel>>(
            $"api/eventos?busqueda={Uri.EscapeDataString(busqueda ?? "")}");

        return Json(eventos);
    }

    [HttpGet]
    public async Task<IActionResult> ConsultarGrpc(int id = 1)
    {
        var detalle = await grpc.ConsultarEventoAsync(id);
        return Json(detalle);
    }

    [Authorize(Roles = "Administrador")]
    public IActionResult Registrar()
    {
        ViewBag.Edicion = false;
        return View("Formulario", new EventoModel());
    }

    [Authorize(Roles = "Administrador")]
    [HttpPost]
    public async Task<IActionResult> Registrar(EventoModel model)
    {
        ViewBag.Edicion = false;

        if (!ModelState.IsValid)
            return View("Formulario", model);

        try
        {
            await api.EnviarAsync<object>(
                HttpMethod.Post, "api/eventos", model);

            TempData["Mensaje"] = "Evento registrado correctamente.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Formulario", model);
        }
    }

    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Editar(int id)
    {
        var evento = await api.GetAsync<EventoModel>($"api/eventos/{id}");

        ViewBag.Edicion = true;
        return View("Formulario", evento);
    }

    [Authorize(Roles = "Administrador")]
    [HttpPost]
    public async Task<IActionResult> Editar(EventoModel model)
    {
        ViewBag.Edicion = true;

        if (!ModelState.IsValid)
            return View("Formulario", model);

        try
        {
            await api.EnviarAsync<object>(
                HttpMethod.Put, $"api/eventos/{model.IdEvento}", model);

            TempData["Mensaje"] = "Evento actualizado correctamente.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Formulario", model);
        }
    }

    [Authorize(Roles = "Administrador")]
    [HttpPost]
    public async Task<IActionResult> Eliminar(int id)
    {
        try
        {
            await api.EnviarAsync<object>(
                HttpMethod.Delete, $"api/eventos/{id}");

            TempData["Mensaje"] = "Evento eliminado correctamente.";
        }
        catch (HttpRequestException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Participante,Administrador")]
    public async Task<IActionResult> Inscribir(int id)
    {
        var evento = await api.GetAsync<EventoModel>($"api/eventos/{id}");

        if (evento.Vacantes <= 0 || evento.FechaHora <= DateTime.Now)
        {
            TempData["Error"] = "El evento no tiene inscripciones disponibles.";
            return RedirectToAction(nameof(Index));
        }

        return View(new InscripcionModel
        {
            IdEvento = id,
            TituloTema = evento.TituloTema,
            Correo = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ?? ""
        });
    }

    [Authorize(Roles = "Participante,Administrador")]
    [HttpPost]
    public async Task<IActionResult> Inscribir(InscripcionModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            await api.EnviarAsync<object>(
                HttpMethod.Post,
                $"api/eventos/{model.IdEvento}/inscripciones",
                model);

            TempData["Mensaje"] = "Inscripción registrada correctamente.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(model);
        }
    }

    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Reporte(
        int? idEvento, string? busqueda, string? estado, int pagina = 1)
    {
        pagina = Math.Max(1, pagina);

        var ruta = $"api/eventos/inscripciones/reporte?pagina={pagina}&cantidad=10"
            + $"&idEvento={idEvento}"
            + $"&busqueda={Uri.EscapeDataString(busqueda ?? "")}"
            + $"&estado={Uri.EscapeDataString(estado ?? "")}";

        var reporte = await api.GetAsync<ReporteModel>(ruta);

        reporte.Eventos = await api.GetAsync<List<EventoModel>>(
            "api/eventos?soloActivos=false");

        reporte.IdEvento = idEvento;
        reporte.Busqueda = busqueda;
        reporte.Estado = estado;

        return View(reporte);
    }

    [Authorize(Roles = "Administrador")]
    [HttpPost]
    public async Task<IActionResult> Cancelar(int id)
    {
        try
        {
            await api.EnviarAsync<object>(
                HttpMethod.Delete,
                $"api/eventos/inscripciones/{id}");

            TempData["Mensaje"] = "Inscripción cancelada correctamente.";
        }
        catch (HttpRequestException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Reporte));
    }
}
