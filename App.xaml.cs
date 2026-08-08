using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using InventarioRepuestos.Data;

namespace InventarioRepuestos
{
    public partial class App : Application
    {
        // Exponemos el DbContext como propiedad estática simple por ahora.
        // Más adelante, cuando lleguemos a Services/ViewModels, esto se puede
        // reemplazar por un contenedor de Inyección de Dependencias más prolijo.
        public static AppDbContext DbContext { get; private set; } = null!;

        // OJO: "async void" - necesario porque usamos "await" adentro para
        // llamar a la API de Gemini. Antes esto no hacía falta porque todo
        // lo que hacíamos con EF Core era síncrono.
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 1. Leer el appsettings.json
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            string connectionString = config.GetConnectionString("DefaultConnection")!;

            // 2. Armar las opciones del DbContext apuntando a Postgres con ese connection string
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseNpgsql(connectionString);

            // 3. Crear la instancia del DbContext, disponible durante toda la app
            DbContext = new AppDbContext(optionsBuilder.Options);
            /*
            // ========== PRUEBA TEMPORAL - BORRAR DESPUÉS DE CONFIRMAR QUE FUNCIONA ==========
            string geminiApiKey = config["GeminiApiKey"]!;
            var importService = new InventarioRepuestos.Import.PurchaseOrderAiImportService(geminiApiKey);

            try
            {
                var factura = await importService.LeerFacturaAsync(@"C:\Temp\factura_kanuni.pdf");

                string mensaje = $"Factura N°: {factura.NumeroFactura}\n";
                mensaje += $"Flete: {factura.Flete}\n";
                mensaje += $"Impuesto: {factura.Impuesto}\n";
                mensaje += $"Líneas encontradas: {factura.Lineas.Count}\n\n";

                foreach (var linea in factura.Lineas.Take(5))   // solo las primeras 5, para no saturar el mensaje
                {
                    mensaje += $"- {linea.ReferenciaProveedor}: {linea.Descripcion} | Cant: {linea.Cantidad} | Total: {linea.ValorTotal}\n";
                }

                MessageBox.Show(mensaje, "Prueba de importación con Gemini");
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Prueba de importación con Gemini - ERROR");
            }
            // ========== FIN DE LA PRUEBA TEMPORAL ==========
            */
        }
    }
}