using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using InventarioRepuestos.Models;

namespace InventarioRepuestos.Import
{
    public partial class ImportPreviewView : Window
    {
        private readonly ImportPreviewViewModel _viewModel;
        private readonly InventarioRepuestos.Services.ProductService _productService;
        private readonly InventarioRepuestos.Services.SupplierService _supplierService;
        private readonly InventarioRepuestos.Services.CategoryService _categoryService;

        public ImportPreviewView()
        {
            InitializeComponent();

            _productService = new InventarioRepuestos.Services.ProductService(App.DbContext);
            _supplierService = new InventarioRepuestos.Services.SupplierService(App.DbContext);
            _categoryService = new InventarioRepuestos.Services.CategoryService(App.DbContext);
            var purchaseOrderService = new InventarioRepuestos.Services.PurchaseOrderService(App.DbContext);
            // NUEVO: necesario para buscar/crear MotorcycleModel y asignar compatibilidades
            var motorcycleModelService = new InventarioRepuestos.Services.MotorcycleModelService(App.DbContext);

            // La API key sale del appsettings.json, igual que el connection string
            string geminiApiKey = App.Configuracion["GeminiApiKey"]!;
            var aiImportService = new PurchaseOrderAiImportService(geminiApiKey);

            _viewModel = new ImportPreviewViewModel(
                _productService, _supplierService, purchaseOrderService, aiImportService, motorcycleModelService);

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
            // NUEVO (Fase 3): si hay líneas con productos inactivos, avisar antes de
            // confirmar (sin bloquear). Si el usuario dice No, no se toca nada.
            int inactivos = _viewModel.LineasConProductosInactivos;
            if (inactivos > 0)
            {
                var respuesta = MessageBox.Show(
                    $"Hay {inactivos} línea(s) con productos inactivos.\n\n¿Confirmar igual?",
                    "Productos inactivos",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (respuesta != MessageBoxResult.Yes)
                    return;   // se cancela; la vista previa queda intacta
            }

            string usuario = string.IsNullOrWhiteSpace(TxtUsuario.Text) ? "Sin especificar" : TxtUsuario.Text;
            _viewModel.ConfirmarImportacion(usuario);
        }

        // Cada vez que alguien elige un producto manual en una fila, refrescamos
        // el resumen de arriba ("X de Y productos reconocidos")
        private void ComboProductoManual_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _viewModel.ActualizarResumen();
        }

        // Abre el diálogo de creación rápida, pre-llenado con los datos que ya
        // leyó la IA de esta línea específica (mismo patrón que BotonQuitarItem_Click
        // de otras pantallas: el DataContext del botón, dentro de una fila del
        // DataGrid, es automáticamente el objeto de esa fila - en este caso, un LineaPreview).
        private void BotonCrearProducto_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.ProveedorSeleccionado is null) return;

            var boton = (Button)sender;
            var linea = (LineaPreview)boton.DataContext;

            var dialogo = new CrearProductoRapidoView(
                _productService,
                _supplierService,
                _categoryService,
                _viewModel.ProveedorSeleccionado.Id,
                linea.Datos.ReferenciaProveedor,
                linea.Datos.Descripcion,
                linea.Datos.PrecioUnitarioConDto)
            {
                Owner = this
            };

            if (dialogo.ShowDialog() == true && dialogo.ProductoCreado is not null)
            {
                // Conectamos el producto recién creado a esta línea, y lo agregamos
                // también a la lista general (para que aparezca en los ComboBox
                // de las demás filas no reconocidas, sin tener que reabrir la pantalla).
                linea.ProductoSeleccionadoManual = dialogo.ProductoCreado;
                _viewModel.TodosLosProductos.Add(dialogo.ProductoCreado);
                _viewModel.ActualizarResumen();
            }
        }

        // NUEVO: abre el diálogo de compatibilidad para esta línea específica.
        // Le pasamos DIRECTAMENTE la lista de la línea (ModelosCompatiblesPropuestos),
        // así que cualquier cambio que el usuario haga adentro ya queda aplicado
        // sin necesitar "recibir" nada de vuelta al cerrar el diálogo.
        private void BotonCompatibilidad_Click(object sender, RoutedEventArgs e)
        {
            var boton = (Button)sender;
            var linea = (LineaPreview)boton.DataContext;

            var dialogo = new EditarCompatibilidadView(linea.ModelosCompatiblesPropuestos, linea.Datos.Descripcion)
            {
                Owner = this
            };

            dialogo.ShowDialog();

            // Como el diálogo modificó la MISMA colección, el texto del botón
            // ("Compatibilidad (3)") no se refresca solo porque TextoCompatibilidad
            // es una propiedad calculada de LineaPreview, no de la colección en sí.
            // Forzamos el refresco manualmente aquí.
            linea.ModelosCompatiblesPropuestos = linea.ModelosCompatiblesPropuestos;
        }

        // NUEVO (Fase 2): abre el diálogo para definir/editar el paquete de esta línea.
        // Al guardar, se re-resuelven los componentes y la línea se actualiza sola.
        private void BotonDefinirPaquete_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.ProveedorSeleccionado is null) return;

            var boton = (Button)sender;
            var linea = (LineaPreview)boton.DataContext;

            var dialogo = new DefinirPaqueteView(
                _supplierService,
                _productService,
                _viewModel.ProveedorSeleccionado,
                linea.Datos.ReferenciaProveedor,
                linea.Datos.Descripcion)
            {
                Owner = this
            };

            if (dialogo.ShowDialog() == true)
            {
                _viewModel.ReresolverLinea(linea);
            }
        }
    }
}
