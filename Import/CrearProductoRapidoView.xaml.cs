using System.Windows;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.Import
{
    public partial class CrearProductoRapidoView : Window
    {
        private readonly CrearProductoRapidoViewModel _viewModel;

        // Expone el producto ya creado, para que quien abrió este diálogo
        // (ImportPreviewView) pueda usarlo apenas se cierre.
        public Product? ProductoCreado => _viewModel.ProductoCreado;

        public CrearProductoRapidoView(
            ProductService productService,
            SupplierService supplierService,
            CategoryService categoryService,
            int supplierId,
            string referenciaProveedor,
            string descripcionSugerida,
            decimal costoInicial)
        {
            InitializeComponent();

            _viewModel = new CrearProductoRapidoViewModel(
                productService, supplierService, categoryService,
                supplierId, referenciaProveedor, descripcionSugerida, costoInicial);

            DataContext = _viewModel;
        }

        private void BotonCrear_Click(object sender, RoutedEventArgs e)
        {
            bool exito = _viewModel.CrearYVincular();

            if (exito)
            {
                // DialogResult = true es lo que le dice a quien llamó
                // ShowDialog() que el usuario SÍ completó la acción (no canceló).
                // Al asignarlo, la ventana se cierra sola automáticamente.
                DialogResult = true;
            }
            // Si no tuvo éxito, NO cerramos - el usuario ve el mensaje de error
            // (MensajeResultado, ya conectado por binding) y puede corregir.
        }

        private void BotonCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
