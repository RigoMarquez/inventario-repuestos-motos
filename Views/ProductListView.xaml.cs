using System.Windows;
using System.Windows.Controls;
using InventarioRepuestos.ViewModels;

namespace InventarioRepuestos.Views
{
    public partial class ProductListView : Window
    {
        private readonly ProductListViewModel _viewModel;

        public ProductListView()
        {
            InitializeComponent();

            // Aquí usamos el DbContext y los Services que ya vive en App.xaml.cs
            var productService = new InventarioRepuestos.Services.ProductService(App.DbContext);
            var categoryService = new InventarioRepuestos.Services.CategoryService(App.DbContext);

            _viewModel = new ProductListViewModel(productService, categoryService);

            DataContext = _viewModel;
        }

        private void BotonBuscar_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.Buscar();
        }

        // NUEVO: cuando el usuario elige una categoría distinta en el ComboBox,
        // volvemos a buscar automáticamente (sin necesitar un botón aparte).
        private void ComboCategoria_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _viewModel.Buscar();
        }
    }
}