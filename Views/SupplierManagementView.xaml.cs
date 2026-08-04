using System.Windows;
using InventarioRepuestos.ViewModels;

namespace InventarioRepuestos.Views
{
    public partial class SupplierManagementView : Window
    {
        private readonly SupplierManagementViewModel _viewModel;

        public SupplierManagementView()
        {
            InitializeComponent();

            var supplierService = new InventarioRepuestos.Services.SupplierService(App.DbContext);
            _viewModel = new SupplierManagementViewModel(supplierService);

            DataContext = _viewModel;
        }

        private void BotonGuardar_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.Guardar();
        }

        private void BotonNuevo_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.NuevoProveedor();
        }
    }
}
