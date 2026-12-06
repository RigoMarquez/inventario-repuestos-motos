using System.Windows;
using System.Windows.Controls;
using InventarioRepuestos.Models;

namespace InventarioRepuestos.Views
{
    public partial class ReceiptView : Window
    {
        // Esta ventana NO usa un ViewModel con INotifyPropertyChanged, porque
        // solo muestra datos que ya no van a cambiar (una venta ya guardada).
        // Le basta con recibir el objeto Sale directo y usarlo como DataContext.
        public ReceiptView(Sale venta)
        {
            InitializeComponent();
            DataContext = venta;

            // Datos del negocio: se leen de appsettings.json (no versionado).
            TxtNegocioNombre.Text = App.NombreNegocio;
            TxtNegocioDireccion.Text = App.DireccionNegocio;
            TxtNegocioTelefono.Text = $"Tel: {App.TelefonoNegocio}";
        }

        // Imprime todo lo que hay dentro del Grid raíz, tal como se ve en pantalla.
        private void BotonImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dialogoImpresion = new PrintDialog();

            // Si el usuario cancela el diálogo de impresión, ShowDialog() devuelve
            // false y no hacemos nada más.
            if (dialogoImpresion.ShowDialog() == true)
            {
                dialogoImpresion.PrintVisual(RaizParaImprimir, "Recibo de Venta");
            }
        }
    }
}
