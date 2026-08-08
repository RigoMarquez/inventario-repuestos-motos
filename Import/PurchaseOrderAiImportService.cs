using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace InventarioRepuestos.Import
{
    // Clase "resultado crudo": una fila leída de la factura, antes de intentar
    // traducirla a un producto real. Así el resto del sistema (la pantalla de
    // vista previa, etc.) no necesita saber que esto vino de una IA.
    public class LineaImportada
    {
        public string ReferenciaProveedor { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public decimal Cantidad { get; set; }
        public decimal PorcentajeDescuento { get; set; }
        public decimal PrecioUnitarioSinDto { get; set; }
        public decimal PrecioUnitarioConDto { get; set; }
        public decimal ValorTotal { get; set; }
    }

    // Los datos de cabecera que también le pedimos a la IA que identifique
    public class FacturaImportada
    {
        public string NumeroFactura { get; set; } = string.Empty;
        public decimal Flete { get; set; }
        public decimal Impuesto { get; set; }
        public decimal RetencionFuente { get; set; }
        public List<LineaImportada> Lineas { get; set; } = new();
    }

    public class PurchaseOrderAiImportService
    {
        private readonly string _apiKey;
        private static readonly HttpClient _httpClient = new HttpClient();

        // Modelo económico, con capa gratuita generosa - ideal para este volumen
        private const string Modelo = "gemini-3.5-flash-lite";

        public PurchaseOrderAiImportService(string apiKey)
        {
            _apiKey = apiKey;
        }

        public async Task<FacturaImportada> LeerFacturaAsync(string rutaArchivoPdf)
        {
            byte[] bytesPdf = File.ReadAllBytes(rutaArchivoPdf);
            string base64Pdf = Convert.ToBase64String(bytesPdf);

            // El "prompt": le decimos a la IA EXACTAMENTE qué forma de JSON
            // queremos de vuelta, para no tener que adivinar cómo interpretarlo.
            string instrucciones = @"
Analiza esta factura de compra de repuestos de moto y extrae la informacion
en el siguiente formato JSON EXACTO, sin ningun texto adicional antes o despues,
sin usar bloques de codigo markdown, solo el JSON puro:

{
  ""numeroFactura"": ""texto"",
  ""flete"": 0,
  ""impuesto"": 0,
  ""retencionFuente"": 0,
  ""lineas"": [
    {
      ""referenciaProveedor"": ""el codigo de referencia del producto"",
      ""descripcion"": ""la descripcion del producto"",
      ""cantidad"": 0,
      ""porcentajeDescuento"": 0,
      ""precioUnitarioSinDto"": 0,
      ""precioUnitarioConDto"": 0,
      ""valorTotal"": 0
    }
  ]
}

Todos los valores numericos deben ser numeros, sin simbolos de moneda ni separadores
de miles. Si algun dato no aparece en la factura, usa 0 o texto vacio segun corresponda.
Incluye TODAS las lineas de producto de la factura, sin omitir ninguna.
";

            var cuerpoSolicitud = new
            {
                contents = new object[]
                {
                    new
                    {
                        parts = new object[]
                        {
                            new { text = instrucciones },
                            new
                            {
                                inline_data = new
                                {
                                    mime_type = "application/pdf",
                                    data = base64Pdf
                                }
                            }
                        }
                    }
                }
            };

            string json = JsonSerializer.Serialize(cuerpoSolicitud);
            string url = $"https://generativelanguage.googleapis.com/v1beta/models/{Modelo}:generateContent?key={_apiKey}";

            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            var respuesta = await _httpClient.SendAsync(request);
            string cuerpoRespuesta = await respuesta.Content.ReadAsStringAsync();

            if (!respuesta.IsSuccessStatusCode)
                throw new InvalidOperationException($"Error de la API de Gemini: {cuerpoRespuesta}");

            // La respuesta de Gemini viene envuelta en su propia estructura
            // (candidates -> [0] -> content -> parts -> [0] -> text) - hay que
            // "desenvolverla" antes de llegar al JSON que nosotros pedimos.
            using var documentoRespuesta = JsonDocument.Parse(cuerpoRespuesta);
            string textoDeGemini = documentoRespuesta.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString() ?? "{}";

            // A veces la IA envuelve la respuesta en ```json ... ``` a pesar de
            // que le pedimos que no lo hiciera - lo quitamos si aparece, por seguridad.
            textoDeGemini = textoDeGemini.Trim();
            if (textoDeGemini.StartsWith("```"))
            {
                int inicio = textoDeGemini.IndexOf('\n') + 1;
                int fin = textoDeGemini.LastIndexOf("```");
                textoDeGemini = textoDeGemini.Substring(inicio, fin - inicio).Trim();
            }

            var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var factura = JsonSerializer.Deserialize<FacturaImportada>(textoDeGemini, opciones);

            return factura ?? new FacturaImportada();
        }
    }
}
