using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using InventarioRepuestos.Models;

namespace InventarioRepuestos.Import
{
    public partial class ImportPreviewView : Window
    {
        private readonly ImportPreviewViewModel _viewModel;

        public ImportPreviewView()
        {
            InitializeComponent();

            var productService = new InventarioRepuestos.Services.ProductService(App.DbContext);
            var supplierService = new InventarioRepuestos.Services.SupplierService(App.DbContext);
            var purchaseOrderService = new InventarioRepuestos.Services.PurchaseOrderService(App.DbContext);

            // La API key sale del appsettings.json, igual que el connection string
            string geminiApiKey = App.Configuracion["GeminiApiKey"]!;
            var aiImportService = new PurchaseOrderAiImportService(geminiApiKey);

            _viewModel = new ImportPreviewViewModel(productService, supplierService, purchaseOrderService, aiImportService);

            DataContext = _viewModel;
        }

        // Microsoft.Win32.OpenFileDialog es el selector de archivos nativo de
        // Windows - no necesita ningún paquete NuGet adicional, ya viene con WPF.
        private void BotonElegirArchivo_Click(object sender, RoutedEventArgs e)
        {
            var dialogo = new OpenFileDialog
            {
                Filter = "Archivos PDF (*.pdf)|*.pdf",
                Title = "Selecciona la factura del proveedor"
            };

            if (dialogo.ShowDialog() == true)
            {
                _viewModel.RutaArchivo = dialogo.FileName;
            }
        }

        // async void SOLO se usa en manejadores de eventos (como este) - en
        // cualquier otro lugar del código, siempre se prefiere "async Task".
        private async void BotonImportar_Click(object sender, RoutedEventArgs e)
        {
            TxtCargando.Visibility = Visibility.Visible;
            await _viewModel.ImportarAsync();
            TxtCargando.Visibility = Visibility.Collapsed;
        }

        private void BotonConfirmar_Click(object sender, RoutedEventArgs e)
        {
            string usuario = string.IsNullOrWhiteSpace(TxtUsuario.Text) ? "Sin especificar" : TxtUsuario.Text;
            _viewModel.ConfirmarImportacion(usuario);
        }

        // Cada vez que alguien elige un producto manual en una fila, refrescamos
        // el resumen de arriba ("X de Y productos reconocidos")
        private void ComboProductoManual_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _viewModel.ActualizarResumen();
        }
    }
}
