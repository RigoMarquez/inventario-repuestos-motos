using System.Windows;
using InventarioRepuestos.ViewModels;

namespace InventarioRepuestos.Views
{
    public partial class ProductManagementView : Window
    {
        private readonly ProductManagementViewModel _viewModel;

        public ProductManagementView()
        {
            InitializeComponent();

            var productService = new InventarioRepuestos.Services.ProductService(App.DbContext);
            var categoryService = new InventarioRepuestos.Services.CategoryService(App.DbContext);

            _viewModel = new ProductManagementViewModel(productService, categoryService);

            DataContext = _viewModel;
        }

        private void BotonGuardar_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.Guardar();
        }

        private void BotonNuevo_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.NuevoProducto();
        }

        private void BotonBuscar_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.Buscar();
        }
    }
}
