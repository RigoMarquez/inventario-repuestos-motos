using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace InventarioRepuestos.Import
{
    // NUEVO: un modelo de moto sugerido por la IA a partir de la descripción
    // (ej. de "AKT125TT/150/235/CBZ160" extraería varias filas como esta).
    // Es solo texto (Marca/Modelo), no está conectado todavía a ningún
    // MotorcycleModel real de la base de datos - esa conexión se hace después,
    // en ImportPreviewViewModel, buscando o creando el modelo correspondiente.
    public class ModeloSugerido
    {
        public string Marca { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
    }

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

        // NUEVO: los modelos de moto que la IA cree que son compatibles,
        // según lo que detectó en la Descripcion. Puede venir vacía, si la
        // descripción no menciona ningún modelo reconocible - en ese caso,
        // el usuario los agrega a mano, igual que hace hoy en "Compatibilidad".
        public List<ModeloSugerido> ModelosSugeridos { get; set; } = new();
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
            // AGREGADO: le pedimos también que identifique los modelos de moto
            // compatibles mencionados dentro de la descripción de cada producto
            // (ej. "AKT125TT/150/235/CBZ160/VIVA115/BEST125" -> varias filas
            // separadas de marca+modelo). Si no logra identificar ninguno con
            // confianza, debe dejar la lista vacía - preferimos que no invente
            // nada, a que sugiera algo incorrecto.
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
      ""valorTotal"": 0,
      ""modelosSugeridos"": [
        { ""marca"": ""AKT"", ""modelo"": ""125 NKD"" }
      ]
    }
  ]
}

Todos los valores numericos deben ser numeros, sin simbolos de moneda ni separadores
de miles. Si algun dato no aparece en la factura, usa 0 o texto vacio segun corresponda.
Incluye TODAS las lineas de producto de la factura, sin omitir ninguna.

Para ""modelosSugeridos"": revisa la descripcion de cada producto en busca de
menciones a modelos de motocicleta compatibles (marcas como AKT, Boxer, Pulsar,
Viva, Vivax, Best, Discover, Dream Neo, FZ, TVS, Yamaha, Bajaj, Honda, Suzuki,
etc, seguidas de un numero o codigo de modelo, a veces separados por ""/"" o ""-"").
Separa cada modelo mencionado en su propia entrada de la lista, con Marca y
Modelo lo mas limpios y estandarizados posible (ej. de ""AKT125TT/150/235""
extrae tres entradas: {marca:""AKT"",modelo:""125TT""}, {marca:""AKT"",modelo:""150""},
{marca:""AKT"",modelo:""235""}). Si la descripcion NO menciona ningun modelo
identificable con razonable seguridad, deja ""modelosSugeridos"" como una lista
vacia [] - es preferible una lista vacia a una sugerencia incorrecta o inventada.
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