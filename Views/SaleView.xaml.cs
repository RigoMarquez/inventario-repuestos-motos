using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using InventarioRepuestos.Models;
using InventarioRepuestos.ViewModels;

namespace InventarioRepuestos.Views
{
    public partial class SaleView : Window
    {
        private readonly SaleViewModel _viewModel;

        public SaleView()
        {
            InitializeComponent();

            var productService = new InventarioRepuestos.Services.ProductService(App.DbContext);
            var saleService = new InventarioRepuestos.Services.SaleService(App.DbContext);

            _viewModel = new SaleViewModel(productService, saleService);

            DataContext = _viewModel;

            // NUEVO: si pegan texto, solo se permite si son caracteres válidos
            // (ver los filtros más abajo).
            DataObject.AddPastingHandler(TxtUsuario, TxtUsuario_OnPaste);
            DataObject.AddPastingHandler(TxtRecibido, TxtRecibido_OnPaste);
            DataObject.AddPastingHandler(TxtDescuento, TxtDescuento_OnPaste);
        }

        // ---- NUEVO: una sola ventana de venta a la vez ----

        // Referencia a la ventana de venta abierta (null si no hay ninguna).
        // Es estática para que cualquier pantalla (Catálogo, menú, etc.) pueda
        // reutilizarla en vez de abrir una nueva.
        private static SaleView? _instanciaActual;

        // Punto de entrada ÚNICO para abrir "Registrar Venta". Si ya hay una
        // ventana abierta, le precarga el producto (si viene) y la trae al
        // frente; si no hay ninguna, crea una nueva. Cuando la ventana se
        // cierra, se "olvida" la referencia para que la próxima vez se cree otra.
        public static void Mostrar(Product? productoInicial = null)
        {
            if (_instanciaActual is null)
            {
                _instanciaActual = new SaleView();
                _instanciaActual.Closed += (s, _) =>
                {
                    if (ReferenceEquals(_instanciaActual, s)) _instanciaActual = null;
                };
                _instanciaActual.Show();
            }
            else
            {
                if (_instanciaActual.WindowState == WindowState.Minimized)
                    _instanciaActual.WindowState = WindowState.Normal;
                _instanciaActual.Activate();   // traerla al frente
            }

            // Si venimos del botón "Vender" del Catálogo, se acumula el producto
            // en la venta que ya está en curso.
            if (productoInicial is not null)
                _instanciaActual._viewModel.PrecargarProducto(productoInicial);
        }

        private void BotonBuscarProducto_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.BuscarProducto();
        }

        private void BotonAgregarItem_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.AgregarItem();
        }

        private void BotonRegistrarVenta_Click(object sender, RoutedEventArgs e)
        {
            // El ViewModel valida que no venga vacío (ya no se rellena solo).
            string usuario = TxtUsuario.Text.Trim();
            _viewModel.RegistrarVenta(usuario);

            // Si la venta se registró con éxito, UltimaVentaRegistrada trae el
            // objeto completo - abrimos el recibo automáticamente con esos datos.
            if (_viewModel.UltimaVentaRegistrada is not null)
            {
                new ReceiptView(_viewModel.UltimaVentaRegistrada).Show();
            }
        }

        private void BotonQuitarItem_Click(object sender, RoutedEventArgs e)
        {
            var boton = (Button)sender;
            var item = (SaleItem)boton.DataContext;
            _viewModel.QuitarItem(item);
        }

        // NUEVO: abre "Gestión de Compatibilidad" con el producto de esta fila
        // ya preseleccionado, igual que el botón del Catálogo. El DataContext
        // del botón (dentro de una fila del DataGrid) es el Product de esa fila.
        private void BotonCompatibilidad_Click(object sender, RoutedEventArgs e)
        {
            var boton = (Button)sender;
            var producto = (Product)boton.DataContext;
            new CompatibilityManagementView(producto).Show();
        }

        // ---- NUEVO: filtros de escritura de los campos ----

        // Usuario: solo letras y espacios (incluye tildes y ñ, para "Juan Pérez").
        private static readonly Regex PatronSoloLetras = new(@"^[A-Za-zÁÉÍÓÚÜÑáéíóúüñ ]+$");
        // Recibido: solo números (pesos enteros, sin puntos ni comas).
        private static readonly Regex PatronSoloNumeros = new(@"^[0-9]+$");

        // Descuento en porcentaje: números y, como máximo, una coma decimal.
        private static readonly Regex PatronPorcentaje = new(@"^[0-9]*,?[0-9]*$");

        private void TxtUsuario_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !PatronSoloLetras.IsMatch(e.Text);
        }

        private void TxtRecibido_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !PatronSoloNumeros.IsMatch(e.Text);
        }

        // En Pesos solo enteros; en Porcentaje se permite una coma decimal.
        private void TxtDescuento_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (_viewModel.TipoDescuentoSeleccionado == TipoDescuento.Porcentaje)
            {
                var texto = ((TextBox)sender).Text + e.Text;
                e.Handled = !PatronPorcentaje.IsMatch(texto);
            }
            else
            {
                e.Handled = !PatronSoloNumeros.IsMatch(e.Text);
            }
        }

        private void TxtUsuario_OnPaste(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(typeof(string)) ||
                !PatronSoloLetras.IsMatch((string)e.DataObject.GetData(typeof(string))))
            {
                e.CancelCommand();
            }
        }

        private void TxtRecibido_OnPaste(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(typeof(string)) ||
                !PatronSoloNumeros.IsMatch((string)e.DataObject.GetData(typeof(string))))
            {
                e.CancelCommand();
            }
        }

        private void TxtDescuento_OnPaste(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(typeof(string)))
            {
                e.CancelCommand();
                return;
            }

            var texto = (string)e.DataObject.GetData(typeof(string));
            bool valido = _viewModel.TipoDescuentoSeleccionado == TipoDescuento.Porcentaje
                ? PatronPorcentaje.IsMatch(texto)
                : PatronSoloNumeros.IsMatch(texto);

            if (!valido) e.CancelCommand();
        }
    }
}
