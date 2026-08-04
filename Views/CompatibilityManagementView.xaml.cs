using System.Windows;
using System.Windows.Controls;
using InventarioRepuestos.Models;
using InventarioRepuestos.ViewModels;

namespace InventarioRepuestos.Views
{
    public partial class CompatibilityManagementView : Window
    {
        private readonly CompatibilityManagementViewModel _viewModel;

        public CompatibilityManagementView()
        {
            InitializeComponent();

            var productService = new InventarioRepuestos.Services.ProductService(App.DbContext);
            var motorcycleModelService = new InventarioRepuestos.Services.MotorcycleModelService(App.DbContext);

            _viewModel = new CompatibilityManagementViewModel(productService, motorcycleModelService);

            DataContext = _viewModel;
        }

        private void BotonBuscarProducto_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.BuscarProducto();
        }

        private void BotonAgregarCompatibilidad_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.AgregarCompatibilidad();
        }

        private void BotonQuitarCompatibilidad_Click(object sender, RoutedEventArgs e)
        {
            var boton = (Button)sender;
            var item = (ProductCompatibility)boton.DataContext;
            _viewModel.QuitarCompatibilidad(item);
        }

        private void BotonCrearModelo_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.CrearNuevoModelo();
        }
    }
}
