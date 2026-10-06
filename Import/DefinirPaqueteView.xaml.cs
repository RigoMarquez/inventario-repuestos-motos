using System.Windows;
using System.Windows.Controls;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.Import
{
    public partial class DefinirPaqueteView : Window
    {
        private readonly DefinirPaqueteViewModel _viewModel;

        public DefinirPaqueteView(SupplierService supplierService, ProductService productService,
                                  Supplier proveedor, string referenciaProveedor, string descripcion)
        {
            InitializeComponent();

            _viewModel = new DefinirPaqueteViewModel(
                supplierService, productService, proveedor, referenciaProveedor, descripcion);
            DataContext = _viewModel;
        }

        private void BotonAgregarComponente_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.AgregarComponente();
        }

        private void BotonQuitarComponente_Click(object sender, RoutedEventArgs e)
        {
            var boton = (Button)sender;
            var componente = (ComponenteEditable)boton.DataContext;
            _viewModel.QuitarComponente(componente);
        }

        private void Boton5050_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.Repartir50_50();
        }

        private void BotonRepartirPrecio_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.RepartirSegunPrecioVenta();
        }

        private void BotonGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.Guardar())
                DialogResult = true;   // cierra el diálogo con éxito
        }

        private void BotonCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
