using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Plugin.Maui.OCR;

namespace Recepcion.Services
{
    public class DatosIne
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public string Curp { get; set; } = string.Empty;
        public string FechaNacimiento { get; set; } = string.Empty;
        public string Sexo { get; set; } = string.Empty;
        public string Domicilio { get; set; } = string.Empty;
    }

    public class OcrService
    {
        public async Task<DatosIne> ExtraerDatosDesdeImagen(byte[] bytesImagen)
        {
            var datos = new DatosIne();
            try
            {
                await OcrPlugin.Default.InitAsync();

                var resultadoOcr = await OcrPlugin.Default.RecognizeTextAsync(bytesImagen);

                string textoCrudo = resultadoOcr.AllText;

                if (!string.IsNullOrWhiteSpace(textoCrudo))
                {
                    datos = ProcesarTextoIne(textoCrudo);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Fallo en ML nativo: {ex.Message}");
            }
            return datos;
        }

        private DatosIne ProcesarTextoIne(string texto)
        {
            var resultado = new DatosIne();

            // 1. Limpiamos saltos de línea y espacios extra para que la IA no se confunda
            string textoLimpio = texto.Replace("\r", " ").Replace("\n", " ");
            textoLimpio = Regex.Replace(textoLimpio, @"\s+", " ").ToUpper(); // Todo a mayúsculas

            // 2. EXTRACCIÓN DE CURP (Buscamos la fórmula exacta en todo el texto)
            var curpMatch = Regex.Match(textoLimpio, @"[A-Z]{4}\d{6}[HM][A-Z]{5}[A-Z0-9]\d");
            if (curpMatch.Success)
            {
                resultado.Curp = curpMatch.Value;
                char sexoLetra = curpMatch.Value[10];
                resultado.Sexo = sexoLetra == 'H' ? "Hombre" : (sexoLetra == 'M' ? "Mujer" : "No definido");

                string year = curpMatch.Value.Substring(4, 2);
                string month = curpMatch.Value.Substring(6, 2);
                string day = curpMatch.Value.Substring(8, 2);
                int yearNum = int.Parse(year);
                string prefijo = yearNum > 30 ? "19" : "20";
                resultado.FechaNacimiento = $"{day}/{month}/{prefijo}{year}";
            }

            // 3. EXTRACCIÓN DE NOMBRE (Buscamos desde la palabra "NOMBRE" hasta "DOMICILIO" o "EDAD")
            var matchNombre = Regex.Match(textoLimpio, @"NOMBRE\s+(.*?)(?=\s+DOMICILIO|\s+DOMICILO|\s+EDAD|$)");
            if (matchNombre.Success)
            {
                resultado.NombreCompleto = matchNombre.Groups[1].Value.Trim();
            }
            else
            {
                resultado.NombreCompleto = "No detectado (Requiere captura más clara)";
            }

            // 4. EXTRACCIÓN DE DOMICILIO (Buscamos desde "DOMICILIO" hasta "CLAVE" o "CURP")
            var matchDomicilio = Regex.Match(textoLimpio, @"(?:DOMICILIO|DOMICILO)\s+(.*?)(?=\s+CLAVE|\s+CURP|\s+ESTADO|$)");
            if (matchDomicilio.Success)
            {
                resultado.Domicilio = matchDomicilio.Groups[1].Value.Trim();
            }
            else
            {
                // Si la foto salió movida y no encontró la palabra, te muestro lo que leyó para depurar
                resultado.Domicilio = textoLimpio;
            }

            return resultado;
        }
    }
}
