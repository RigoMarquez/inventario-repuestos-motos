using System.Windows;
using System.Windows.Controls;
using InventarioRepuestos.Models;
using InventarioRepuestos.ViewModels;

namespace InventarioRepuestos.Views
{
    public partial class VentasRegistradasView : Window
    {
        private readonly VentasRegistradasViewModel _viewModel;

        public VentasRegistradasView()
        {
            InitializeComponent();

            var saleService = new InventarioRepuestos.Services.SaleService(App.DbContext);
            _viewModel = new VentasRegistradasViewModel(saleService);

            DataContext = _viewModel;
        }

        private void BotonBuscar_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.Buscar();
        }

        private void BotonAnular_Click(object sender, RoutedEventArgs e)
        {
            var boton = (Button)sender;
            var venta = (Sale)boton.DataContext;

            // Confirmación: anular devuelve stock, así que mejor preguntar.
            var respuesta = MessageBox.Show(
                $"¿Seguro que quieres anular la venta {venta.NumeroFactura}?\n\n" +
                "Se devolverá el stock de sus productos y la venta quedará marcada como Anulada.",
                "Confirmar anulación",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (respuesta == MessageBoxResult.Yes)
                _viewModel.AnularVenta(venta);
        }
    }
}
