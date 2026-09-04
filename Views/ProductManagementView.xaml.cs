using System.Windows;
using System.Windows.Controls;
using InventarioRepuestos.Models;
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
        // Cuando cambian los filtros de Categoría o Marca en la tabla,
        // volvemos a buscar automáticamente (mismo patrón que el Catálogo).
        private void ComboCategoriaFiltro_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _viewModel.Buscar();
        }
        private void ComboMarcaFiltro_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _viewModel.Buscar();
        }
        // NUEVO: abre "Gestión de Compatibilidad" con el producto de esta fila
        // ya preseleccionado, exactamente el mismo patrón que ya usamos en
        // ProductListView.xaml.cs (el DataContext del botón, dentro de una fila
        // del DataGrid, es automáticamente el objeto de esa fila - un Product).
        private void BotonCompatibilidad_Click(object sender, RoutedEventArgs e)
        {
            var boton = (Button)sender;
            var producto = (Product)boton.DataContext;
            new CompatibilityManagementView(producto).Show();
        }
    }
}