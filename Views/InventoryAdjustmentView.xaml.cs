using System.Windows;
using InventarioRepuestos.ViewModels;

namespace InventarioRepuestos.Views
{
    public partial class InventoryAdjustmentView : Window
    {
        private readonly InventoryAdjustmentViewModel _viewModel;

        public InventoryAdjustmentView()
        {
            InitializeComponent();

            var productService = new InventarioRepuestos.Services.ProductService(App.DbContext);
            var inventoryService = new InventarioRepuestos.Services.InventoryService(App.DbContext);
            _viewModel = new InventoryAdjustmentViewModel(productService, inventoryService);

            DataContext = _viewModel;
        }

        private void BotonBuscar_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.Buscar();
        }

        private void BotonRegistrarAjuste_Click(object sender, RoutedEventArgs e)
        {
            string usuario = string.IsNullOrWhiteSpace(TxtUsuario.Text) ? "Sin especificar" : TxtUsuario.Text;
            _viewModel.RegistrarAjuste(usuario);
        }

        // Los RadioButton no tienen INotifyPropertyChanged propia hacia el ViewModel como
        // los TextBox, así que aquí, con el mismo patrón de siempre (manejar el
        // evento), le avisamos manualmente al ViewModel cuál quedó seleccionado.
        //
        // Como RadioSumar tiene IsChecked="True" en el XAML, WPF dispara
        // este evento Checked DURANTE InitializeComponent() - es decir, ANTES
        // de que el constructor llegue a crear _viewModel. Por eso el chequeo
        // "is not null": evita el NullReferenceException en ese primer disparo,
        // ya que en ese momento no hay nada que actualizar todavía.
        private void RadioSumar_Checked(object sender, RoutedEventArgs e)
        {
            if (_viewModel is not null)
                _viewModel.EsAjustePositivo = true;
        }

        private void RadioRestar_Checked(object sender, RoutedEventArgs e)
        {
            if (_viewModel is not null)
                _viewModel.EsAjustePositivo = false;
        }
    }
}