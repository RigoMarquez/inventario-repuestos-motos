using System.Windows;
using InventarioRepuestos.ViewModels;

namespace InventarioRepuestos.Views
{
    public partial class CategoryManagementView : Window
    {
        private readonly CategoryManagementViewModel _viewModel;

        public CategoryManagementView()
        {
            InitializeComponent();

            var categoryService = new InventarioRepuestos.Services.CategoryService(App.DbContext);
            _viewModel = new CategoryManagementViewModel(categoryService);

            DataContext = _viewModel;
        }

        private void BotonGuardar_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.Guardar();
        }

        private void BotonNueva_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.NuevaCategoria();
        }
    }
}
