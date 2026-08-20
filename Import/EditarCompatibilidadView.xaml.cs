using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace InventarioRepuestos.Import
{
    public partial class EditarCompatibilidadView : Window
    {
        private readonly EditarCompatibilidadViewModel _viewModel;

        // Recibe DIRECTAMENTE la ObservableCollection de la línea (no una copia).
        // Como es la misma referencia en memoria, cualquier cambio que se haga
        // aquí (agregar/quitar) ya queda reflejado en LineaPreview sin necesitar
        // "guardar" nada al cerrar - por eso este diálogo no usa el patrón
        // DialogResult que sí usamos en CrearProductoRapidoView (ese SÍ creaba
        // algo nuevo en la base de datos y necesitaba confirmar/cancelar).
        public EditarCompatibilidadView(ObservableCollection<ModeloSugerido> modelos, string descripcionProducto)
        {
            InitializeComponent();

            _viewModel = new EditarCompatibilidadViewModel(modelos, descripcionProducto);
            DataContext = _viewModel;
        }

        private void BotonAgregar_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.AgregarModelo();
        }

        private void BotonQuitar_Click(object sender, RoutedEventArgs e)
        {
            var boton = (Button)sender;
            var modelo = (ModeloSugerido)boton.DataContext;
            _viewModel.QuitarModelo(modelo);
        }

        private void BotonCerrar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
