using System.Windows;
using System.Windows.Controls;
using InventarioRepuestos.Models;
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
        // Cuando el usuario elige una categoría distinta en el ComboBox,
        // volvemos a buscar automáticamente (sin necesitar un botón aparte).
        private void ComboCategoria_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _viewModel.Buscar();
        }
        // NUEVO: mismo patrón, pero para el filtro de marca.
        private void ComboMarca_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _viewModel.Buscar();
        }
        // Abre "Gestión de Compatibilidad" con el producto de esta fila
        // ya preseleccionado, usando el constructor sobrecargado que agregamos.
        // Mismo patrón de siempre: el DataContext del botón (dentro de una fila
        // del DataGrid) es automáticamente el objeto de esa fila - en este caso, un Product.
        private void BotonCompatibilidad_Click(object sender, RoutedEventArgs e)
        {
            var boton = (Button)sender;
            var producto = (Product)boton.DataContext;
            // .Show() (no ShowDialog()) porque no es un diálogo bloqueante -
            // el usuario puede seguir usando el Catálogo mientras la tiene abierta,
            // igual que las demás pantallas de gestión del proyecto.
            new CompatibilityManagementView(producto).Show();
        }

        // NUEVO: manda el producto de esta fila a "Registrar Venta" ya precargado
        // en "Productos en esta venta" (cantidad 1 y su precio de venta por
        // defecto). Abrimos una ventana de venta nueva con el constructor
        // sobrecargado, igual patrón que el botón de compatibilidad de arriba.
        private void BotonVender_Click(object sender, RoutedEventArgs e)
        {
            var boton = (Button)sender;
            var producto = (Product)boton.DataContext;
            new SaleView(producto).Show();
        }
    }
}