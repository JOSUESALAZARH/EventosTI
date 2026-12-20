using Microsoft.AspNetCore.Authentication;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace EventosTI.Cliente.Services;

public interface IApiService
{
    Task<T> GetAsync<T>(string ruta);
    Task<T> EnviarAsync<T>(HttpMethod metodo, string ruta, object? datos = null);
}

public class ApiService(
    HttpClient client,
    IHttpContextAccessor contextAccessor) : IApiService
{
    private static readonly JsonSerializerOptions OpcionesJson =
        new(JsonSerializerDefaults.Web);

    public Task<T> GetAsync<T>(string ruta)
    {
        return EnviarAsync<T>(HttpMethod.Get, ruta);
    }

    public async Task<T> EnviarAsync<T>(
        HttpMethod metodo, string ruta, object? datos = null)
    {
        using var request = new HttpRequestMessage(metodo, ruta);

        var context = contextAccessor.HttpContext;

        if (context != null)
        {
            var token = await context.GetTokenAsync("access_token");

            if (!string.IsNullOrEmpty(token))
                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
        }

        if (datos != null)
        {
            request.Content = JsonContent.Create(
                datos, options: OpcionesJson);
        }

        using var response = await client.SendAsync(request);

        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            var mensaje = $"Error de la API: {(int)response.StatusCode}";

            try
            {
                using var documento = JsonDocument.Parse(json);

                var error = documento.RootElement;

                if (error.ValueKind == JsonValueKind.Object)
                {
                    if (error.TryGetProperty("mensaje", out var detalle)
                        && detalle.ValueKind == JsonValueKind.String)
                    {
                        mensaje = detalle.GetString() ?? mensaje;
                    }
                    else if (error.TryGetProperty("title", out var titulo)
                        && titulo.ValueKind == JsonValueKind.String)
                    {
                        mensaje = titulo.GetString() ?? mensaje;
                    }
                }
            }
            catch (JsonException)
            {
            }

            throw new HttpRequestException(mensaje);
        }

        var resultado = JsonSerializer.Deserialize<T>(json, OpcionesJson);

        if (resultado is null)
            throw new HttpRequestException("Respuesta inválida de la API.");

        return resultado;
    }
}
