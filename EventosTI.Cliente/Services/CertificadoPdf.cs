using EventosTI.Cliente.Models;
using System.Text;

namespace EventosTI.Cliente.Services;

public static class CertificadoPdf
{
    public static byte[] Generar(CertificadoModel certificado)
    {
        var contenido = new StringBuilder();

        void Texto(string valor, int x, int y, int tamano,
            string fuente = "F1", string color = "0.08 0.13 0.23")
        {
            valor = valor.Replace("\\", "\\\\")
                .Replace("(", "\\(")
                .Replace(")", "\\)")
                .Replace("\r", " ")
                .Replace("\n", " ");

            contenido.AppendLine(
                $"{color} rg BT /{fuente} {tamano} Tf 1 0 0 1 {x} {y} Tm ({valor}) Tj ET");
        }

        contenido.AppendLine("1 1 1 rg 0 0 842 595 re f");
        contenido.AppendLine("0.18 0.34 0.80 RG 3 w 24 24 794 547 re S");
        contenido.AppendLine("0.07 0.13 0.24 rg 40 490 762 60 re f");

        Texto("EVENTOSTI", 65, 515, 24, "F2", "1 1 1");

        Texto("CERTIFICADO DE ASISTENCIA", 65, 446, 30, "F2");
        Texto("Se otorga el presente certificado a:", 65, 410, 15);

        var y = 375;

        foreach (var linea in Dividir(certificado.NombreCompleto, 64))
        {
            var tamano = Math.Min(25, 680 / Math.Max(1, linea.Length));
            Texto(linea, 65, y, tamano, "F2");
            y -= 26;
        }

        y -= 6;
        Texto("Por su participación en el evento tecnológico:", 65, y, 15);

        y -= 30;

        foreach (var linea in Dividir(certificado.TituloTema, 70))
        {
            var tamano = Math.Min(20, 680 / Math.Max(1, linea.Length));
            Texto(linea, 65, y, tamano, "F2");
            y -= 22;
        }

        y -= 8;
        Texto($"Fecha: {certificado.FechaHora:dd/MM/yyyy}", 65, y, 14);
        Texto($"Duración: {certificado.DuracionHoras} horas", 430, y, 14);

        contenido.AppendLine("0.18 0.34 0.80 RG 1 w 65 105 m 777 105 l S");

        Texto("Registro de asistencia validado por EventosTI", 65, 82, 12);
        Texto($"Código: ET-{certificado.IdInscripcion:D6}", 65, 61, 12, "F2");

        var stream = Encoding.Latin1.GetBytes(contenido.ToString());

        var objetos = new List<byte[]>
        {
            Encoding.Latin1.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"),
            Encoding.Latin1.GetBytes("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"),
            Encoding.Latin1.GetBytes(
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 595] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>"),
            Encoding.Latin1.GetBytes(
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"),
            Encoding.Latin1.GetBytes(
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"),
            Encoding.Latin1.GetBytes($"<< /Length {stream.Length} >>\nstream\n")
                .Concat(stream)
                .Concat(Encoding.Latin1.GetBytes("\nendstream"))
                .ToArray()
        };

        using var memoria = new MemoryStream();

        void Escribir(string valor)
        {
            memoria.Write(Encoding.Latin1.GetBytes(valor));
        }

        Escribir("%PDF-1.4\n%");
        memoria.Write(new byte[] { 226, 227, 207, 211 });
        Escribir("\n");

        var posiciones = new List<long>();

        for (int i = 0; i < objetos.Count; i++)
        {
            posiciones.Add(memoria.Position);
            Escribir($"{i + 1} 0 obj\n");
            memoria.Write(objetos[i]);
            Escribir("\nendobj\n");
        }

        var inicioXref = memoria.Position;

        Escribir($"xref\n0 {objetos.Count + 1}\n");
        Escribir("0000000000 65535 f \n");

        foreach (var posicion in posiciones)
            Escribir($"{posicion:D10} 00000 n \n");

        Escribir($"trailer\n<< /Size {objetos.Count + 1} /Root 1 0 R >>\n");
        Escribir($"startxref\n{inicioXref}\n%%EOF");

        return memoria.ToArray();
    }

    private static IEnumerable<string> Dividir(string texto, int maximo)
    {
        while (texto.Length > maximo)
        {
            var indice = texto.LastIndexOf(' ', maximo);

            if (indice <= 0)
                indice = maximo;

            yield return texto[..indice].Trim();
            texto = texto[indice..].Trim();
        }

        yield return texto;
    }
}
