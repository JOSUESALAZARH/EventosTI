using System.Globalization;
using System.Text;
using EventosTI.Cliente.Models;

namespace EventosTI.Cliente.Services;

public static class CertificadoAmpliadoPdf
{
    private static readonly Encoding Codificacion = Encoding.Latin1;

    private static string Escapar(string valor)
    {
        return valor
            .Replace("\\", "\\\\")
            .Replace("(", "\\(")
            .Replace(")", "\\)")
            .Replace("\r", " ")
            .Replace("\n", " ");
    }

    private static double Medir(string texto, double tamano)
    {
        double ancho = 0;

        foreach (var letra in texto.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letra) ==
                UnicodeCategory.NonSpacingMark)
                continue;

            ancho += letra switch
            {
                ' ' => 0.278,
                'i' or 'l' or 'I' or '!' or '.' or ',' => 0.278,
                'm' or 'M' or 'W' or 'w' => 0.85,
                't' or 'f' or 'r' => 0.35,
                _ when char.IsUpper(letra) => 0.67,
                _ when char.IsDigit(letra) => 0.556,
                _ => 0.52
            };
        }

        return ancho * tamano;
    }

    private static List<string> Dividir(string texto, double tamano, double maximo)
    {
        var lineas = new List<string>();
        var linea = "";

        foreach (var palabra in texto.Split(
            ' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidata = linea.Length == 0
                ? palabra
                : linea + " " + palabra;

            if (Medir(candidata, tamano) > maximo && linea.Length > 0)
            {
                lineas.Add(linea);
                linea = palabra;
            }
            else
            {
                linea = candidata;
            }
        }

        if (linea.Length > 0)
            lineas.Add(linea);

        return lineas;
    }

    public static byte[] Generar(
        PanelCertificadoModel certificado, string url)
    {
        var contenido = new StringBuilder();
        var cultura = CultureInfo.GetCultureInfo("es-PE");

        string Numero(double valor)
        {
            return valor.ToString("0.##", CultureInfo.InvariantCulture);
        }

        void Centrar(string texto, double tamano, double y,
            string fuente = "F1", string color = "0.08 0.16 0.27")
        {
            while (Medir(texto, tamano) > 710 && tamano > 9)
                tamano -= 0.5;

            var x = (842 - Medir(texto, tamano)) / 2;

            contenido.AppendLine(
                $"BT /{fuente} {Numero(tamano)} Tf " +
                $"{color} rg 1 0 0 1 {Numero(x)} {Numero(y)} Tm " +
                $"({Escapar(texto)}) Tj ET");
        }

        contenido.AppendLine("0.98 0.97 0.94 rg 0 0 842 595 re f");
        contenido.AppendLine("0.07 0.15 0.25 RG 3 w 20 20 802 555 re S");
        contenido.AppendLine("0.72 0.55 0.27 RG 1.4 w 30 30 782 535 re S");
        contenido.AppendLine("0.72 0.55 0.27 RG 0.7 w 36 36 770 523 re S");

        contenido.AppendLine("0.08 0.16 0.27 rg 36 540 770 19 re f");
        contenido.AppendLine("0.08 0.16 0.27 rg 36 36 770 19 re f");

        Centrar("EVENTOS TI", 19, 500, "F2");

        contenido.AppendLine("0.72 0.55 0.27 RG 1 w 270 480 m 572 480 l S");

        var tipo = certificado.TipoCertificado == "CURSO"
            ? "CURSO" : "CAPACITACIÓN";

        Centrar("CERTIFICADO DE " + tipo, 30, 440, "F2");

        Centrar("Se otorga el presente certificado a", 16, 402);

        var nombreTamano = 33.0;
        var nombre = certificado.NombreCompleto;

        while (Medir(nombre, nombreTamano) > 710 && nombreTamano > 16)
            nombreTamano -= 1;

        var lineasNombre = Dividir(nombre, nombreTamano, 710);
        var y = 355.0;

        foreach (var linea in lineasNombre)
        {
            Centrar(linea, nombreTamano, y, "F3");
            y -= nombreTamano + 6;
        }

        y -= 5;

        Centrar(
            tipo == "CURSO"
                ? "Por su participación en el curso"
                : "Por su participación en la actividad de capacitación",
            16, y);

        y -= 34;

        var tituloTamano = 23.0;
        var lineasTitulo = Dividir(
            certificado.TituloTema, tituloTamano, 700);

        while (lineasTitulo.Count > 3 && tituloTamano > 13)
        {
            tituloTamano -= 1;

            lineasTitulo = Dividir(
                certificado.TituloTema, tituloTamano, 700);
        }

        foreach (var linea in lineasTitulo)
        {
            Centrar(linea, tituloTamano, y, "F2");
            y -= tituloTamano + 5;
        }

        y -= 6;

        Centrar(
            $"Con una duración de {certificado.DuracionHoras} horas.",
            15, y);

        y -= 30;

        Centrar(
            $"Lima, {certificado.FechaHora.ToString(
                "d 'de' MMMM 'de' yyyy", cultura)}",
            15, y);

        contenido.AppendLine(
            "0.72 0.55 0.27 RG 1 w 265 112 m 577 112 l S");

        Centrar("CÓDIGO ÚNICO DE VERIFICACIÓN", 11, 92, "F2");

        Centrar(
            certificado.CodigoCertificado.ToString("D"),
            11, 74);

        if (!string.IsNullOrWhiteSpace(url))
            Centrar(url, 8, 60);

        var datos = Codificacion.GetBytes(contenido.ToString());

        var objetos = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",

            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",

            "<< /Type /Page /Parent 2 0 R " +
            "/MediaBox [0 0 842 595] " +
            "/Resources << /Font << /F1 4 0 R " +
            "/F2 5 0 R /F3 6 0 R >> >> " +
            "/Contents 7 0 R >>",

            "<< /Type /Font /Subtype /Type1 " +
            "/BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",

            "<< /Type /Font /Subtype /Type1 " +
            "/BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>",

            "<< /Type /Font /Subtype /Type1 " +
            "/BaseFont /Times-BoldItalic /Encoding /WinAnsiEncoding >>",

            $"<< /Length {datos.Length} >>\n" +
            $"stream\n{contenido}endstream"
        };

        using var memoria = new MemoryStream();

        void Escribir(string texto)
        {
            memoria.Write(Codificacion.GetBytes(texto));
        }

        Escribir("%PDF-1.4\n%âãÏÓ\n");

        var posiciones = new List<long> { 0 };

        for (var i = 0; i < objetos.Length; i++)
        {
            posiciones.Add(memoria.Position);

            Escribir(
                $"{i + 1} 0 obj\n{objetos[i]}\nendobj\n");
        }

        var xref = memoria.Position;

        Escribir(
            $"xref\n0 {posiciones.Count}\n" +
            "0000000000 65535 f \n");

        foreach (var posicion in posiciones.Skip(1))
        {
            Escribir(posicion.ToString(
                "D10", CultureInfo.InvariantCulture) + " 00000 n \n");
        }

        Escribir(
            $"trailer\n<< /Size {posiciones.Count} /Root 1 0 R >>\n" +
            $"startxref\n{xref}\n%%EOF\n");

        return memoria.ToArray();
    }
}
