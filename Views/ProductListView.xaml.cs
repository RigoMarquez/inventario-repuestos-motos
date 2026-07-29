using System.Windows;
using InventarioRepuestos.ViewModels;

namespace InventarioRepuestos.Views
{
    public partial class ProductListView : Window
    {
        private readonly ProductListViewModel _viewModel;

        public ProductListView()
        {
            InitializeComponent();

            // Aquí usamos el DbContext y el ProductService que ya vive en App.xaml.cs
            var productService = new InventarioRepuestos.Services.ProductService(App.DbContext);
            _viewModel = new ProductListViewModel(productService);

            DataContext = _viewModel;
        }

        private void BotonBuscar_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.Buscar();
        }
    }
}
