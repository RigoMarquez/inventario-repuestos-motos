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

        // Exponemos también la configuración completa (appsettings.json) como
        // propiedad estática - así cualquier View puede leer, por ejemplo,
        // App.Configuracion["GeminiApiKey"] sin tener que volver a leer el
        // archivo cada vez.
        public static IConfiguration Configuracion { get; private set; } = null!;

        // Datos del negocio que salen en el recibo. Se leen de appsettings.json
        // (archivo local, excluido de Git) para no publicar la dirección ni el
        // teléfono reales. Si faltan, se usan valores genéricos.
        public static string NombreNegocio => Configuracion?["Negocio:Nombre"] ?? "Mi Negocio";
        public static string DireccionNegocio => Configuracion?["Negocio:Direccion"] ?? "Dirección de ejemplo";
        public static string TelefonoNegocio => Configuracion?["Negocio:Telefono"] ?? "000 000 0000";

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 1. Leer el appsettings.json
            Configuracion = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            string connectionString = Configuracion.GetConnectionString("DefaultConnection")!;

            // 2. Armar las opciones del DbContext apuntando a Postgres con ese connection string
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseNpgsql(connectionString);

            // 3. Crear la instancia del DbContext, disponible durante toda la app
            DbContext = new AppDbContext(optionsBuilder.Options);
        }
    }
}