using System.Net;
using System.Security.Claims;
using EventosTI.Cliente.Models;
using EventosTI.Cliente.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosTI.Cliente.Controllers;

[Authorize]
public class PanelController(IApiService api) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Calendario(int? anio, int? mes)
    {
        var hoy = DateTime.Today;
        var a = anio ?? hoy.Year;
        var m = mes ?? hoy.Month;

        if (a < 1900 || a > 9998 || m < 1 || m > 12)
            return BadRequest();

        var eventos = await api.GetAsync<List<PanelEventoModel>>(
            $"api/panel/calendario?anio={a}&mes={m}");

        return View(new PanelCalendarioModel
        {
            Mes = new DateTime(a, m, 1),
            Eventos = eventos
        });
    }

    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Participantes(string? busqueda)
    {
        ViewBag.Busqueda = busqueda;

        var datos = await api.GetAsync<List<PanelParticipanteModel>>(
            "api/panel/participantes?busqueda=" +
            Uri.EscapeDataString(busqueda ?? ""));

        return View(datos);
    }

    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Historial(int id)
    {
        var participantes =
            await api.GetAsync<List<PanelParticipanteModel>>(
                "api/panel/participantes");

        var participante = participantes.FirstOrDefault(
            x => x.IdParticipante == id);

        if (participante is null)
            return NotFound();

        var historial = await api.GetAsync<List<PanelHistorialModel>>(
            $"api/panel/participantes/{id}/historial");

        return View(new PanelHistorialPaginaModel
        {
            Participante = participante,
            Historial = historial
        });
    }

    [Authorize(Roles = "Administrador,Participante")]
    public async Task<IActionResult> Certificados()
    {
        var certificados =
            await api.GetAsync<List<PanelCertificadoModel>>(
                "api/panel/certificados");

        return View(certificados);
    }

    [Authorize(Roles = "Administrador,Participante")]
    public async Task<IActionResult> DescargarCertificado(int id)
    {
        try
        {
            var certificado =
                await api.GetAsync<PanelCertificadoModel>(
                    $"api/panel/certificados/{id}");

            var url = Url.Action(
                "Verificar",
                "Panel",
                new { codigo = certificado.CodigoCertificado },
                Request.Scheme);

            var archivo = CertificadoAmpliadoPdf.Generar(
                certificado, url ?? "");

            return File(
                archivo,
                "application/pdf",
                $"Certificado-{id}.pdf");
        }
        catch (HttpRequestException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Certificados));
        }
    }

    [AllowAnonymous]
    public async Task<IActionResult> Verificar(string? codigo)
    {
        ViewBag.Codigo = codigo;

        if (string.IsNullOrWhiteSpace(codigo))
            return View();

        if (!Guid.TryParse(codigo, out var identificador))
        {
            ViewBag.Error = "Ingrese un codigo valido.";
            return View();
        }

        try
        {
            var certificado =
                await api.GetAsync<PanelCertificadoModel>(
                    $"api/panel/certificados/verificar/{identificador:D}");

            return View(certificado);
        }
        catch (HttpRequestException ex)
        {
            ViewBag.Error = ex.StatusCode == HttpStatusCode.NotFound
                ? "El certificado no es valido o ya no esta disponible."
                : "No se pudo verificar el certificado.";

            return View();
        }
    }

    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Usuarios(string? busqueda)
    {
        ViewBag.Busqueda = busqueda;

        var id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
            User.FindFirst("sub")?.Value;

        ViewBag.IdUsuario = int.TryParse(id, out var valor) ? valor : 0;

        var usuarios = await api.GetAsync<List<PanelUsuarioModel>>(
            "api/panel/usuarios?busqueda=" +
            Uri.EscapeDataString(busqueda ?? ""));

        return View(usuarios);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> ActualizarUsuario(
        int id, string rol, bool activo, string? busqueda)
    {
        try
        {
            await api.EnviarAsync<object>(
                HttpMethod.Put,
                $"api/panel/usuarios/{id}",
                new { Rol = rol, Activo = activo });

            TempData["Mensaje"] = "Usuario actualizado correctamente.";
        }
        catch (HttpRequestException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Usuarios), new { busqueda });
    }
}
