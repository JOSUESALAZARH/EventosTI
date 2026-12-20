using EventosTI.Cliente.Models;
using EventosTI.Cliente.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EventosTI.Cliente.Controllers;

public class CuentaController(IApiService api) : Controller
{
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var resultado = await api.EnviarAsync<AuthResponseModel>(
                HttpMethod.Post, "api/auth/login", model);

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, resultado.NombreCompleto),
                new Claim(ClaimTypes.Email, resultado.Correo),
                new Claim(ClaimTypes.Role, resultado.Rol)
            };

            var identidad = new ClaimsIdentity(
                claims, CookieAuthenticationDefaults.AuthenticationScheme);

            var propiedades = new AuthenticationProperties
            {
                IsPersistent = false,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            };

            propiedades.StoreTokens(new[]
            {
                new AuthenticationToken
                {
                    Name = "access_token",
                    Value = resultado.Token
                }
            });

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identidad),
                propiedades);

            return RedirectToAction("Index", "Eventos");
        }
        catch (HttpRequestException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(model);
        }
    }

    public IActionResult Registro()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Registro(RegistroModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            await api.EnviarAsync<object>(
                HttpMethod.Post, "api/auth/registro", model);

            TempData["Mensaje"] = "Cuenta creada. Ya puedes iniciar sesión.";
            return RedirectToAction(nameof(Login));
        }
        catch (HttpRequestException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(model);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToAction("Index", "Eventos");
    }

    public IActionResult Denegado()
    {
        TempData["Error"] = "No tienes permisos para realizar esta operación.";
        return RedirectToAction("Index", "Eventos");
    }
}
