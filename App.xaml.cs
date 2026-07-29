using System.IO;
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

        protected override void OnStartup(StartupEventArgs e)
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

            // ========== PRUEBA TEMPORAL - BORRAR DESPUÉS DE CONFIRMAR QUE FUNCIONA ==========
            /*
            var productService = new InventarioRepuestos.Services.ProductService(DbContext);
            var resultados = productService.BuscarPorNombre("farola boxer");

            string mensaje = $"Se encontraron {resultados.Count} resultado(s):\n\n";
            foreach (var p in resultados)
            {
                mensaje += $"- {p.Nombre} ({p.Marca}) - Precio: {p.PrecioVenta:C0} - Stock: {p.StockActual}\n";
            }
            MessageBox.Show(mensaje, "Prueba de ProductService");
            // ========== FIN DE LA PRUEBA TEMPORAL ==========
            */
        }
    }
}