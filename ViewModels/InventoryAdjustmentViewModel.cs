using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.ViewModels
{
    public class InventoryAdjustmentViewModel : INotifyPropertyChanged
    {
        private readonly ProductService _productService;
        private readonly InventoryService _inventoryService;

        public InventoryAdjustmentViewModel(ProductService productService, InventoryService inventoryService)
        {
            _productService = productService;
            _inventoryService = inventoryService;

            // Cargar el catálogo completo al abrir, igual que en ProductListViewModel
            // (antes la lista arrancaba vacía hasta que el usuario buscaba algo)
            ResultadosBusqueda = new ObservableCollection<Product>(_productService.ObtenerTodos());
        }

        // ---------------- PROPIEDADES CON INotifyPropertyChanged ----------------

        private string _textoBusqueda = string.Empty;
        public string TextoBusqueda
        {
            get => _textoBusqueda;
            set { _textoBusqueda = value; OnPropertyChanged(nameof(TextoBusqueda)); }
        }

        private ObservableCollection<Product> _resultadosBusqueda = new();
        public ObservableCollection<Product> ResultadosBusqueda
        {
            get => _resultadosBusqueda;
            set { _resultadosBusqueda = value; OnPropertyChanged(nameof(ResultadosBusqueda)); }
        }

        // El producto que el usuario seleccionó de los resultados, para ajustarle el stock
        private Product? _productoSeleccionado;
        public Product? ProductoSeleccionado
        {
            get => _productoSeleccionado;
            set
            {
                _productoSeleccionado = value;
                OnPropertyChanged(nameof(ProductoSeleccionado));
                // Cuando cambia el producto seleccionado, también "avisamos" que el
                // stock mostrado en pantalla debería refrescarse (ver más abajo)
                OnPropertyChanged(nameof(StockActualTexto));
            }
        }

        private decimal _cantidadAjuste;
        public decimal CantidadAjuste
        {
            get => _cantidadAjuste;
            set { _cantidadAjuste = value; OnPropertyChanged(nameof(CantidadAjuste)); }
        }

        // Opcional - solo se usa si el usuario SÍ conoce el costo de las
        // unidades que está agregando (ej. "sé que esta unidad costó $X").
        // Si queda vacío, InventoryService NO toca el CostoPromedio - es la opción
        // más segura, porque asumir $0 siempre distorsiona el promedio hacia abajo.
        // Es texto (no decimal directo) porque un TextBox vacío no convierte limpio
        // a decimal? sin esto - lo parseamos nosotros mismos al usarlo en RegistrarAjuste.
        private string _costoUnitarioTexto = string.Empty;
        public string CostoUnitarioTexto
        {
            get => _costoUnitarioTexto;
            set { _costoUnitarioTexto = value; OnPropertyChanged(nameof(CostoUnitarioTexto)); }
        }

        private bool _esAjustePositivo = true;   // true = sumar, false = restar
        public bool EsAjustePositivo
        {
            get => _esAjustePositivo;
            set { _esAjustePositivo = value; OnPropertyChanged(nameof(EsAjustePositivo)); }
        }

        private string _nota = string.Empty;
        public string Nota
        {
            get => _nota;
            set { _nota = value; OnPropertyChanged(nameof(Nota)); }
        }

        private string _mensajeResultado = string.Empty;
        public string MensajeResultado
        {
            get => _mensajeResultado;
            set { _mensajeResultado = value; OnPropertyChanged(nameof(MensajeResultado)); }
        }

        // Propiedad "calculada": no tiene su propio campo _guardado, se arma al vuelo
        // a partir de ProductoSeleccionado. Por eso avisamos su cambio manualmente
        // arriba, en el set de ProductoSeleccionado (nadie más la dispara sola).
        // Ahora también muestra el CostoPromedio actual, para ver en vivo el efecto
        // de cada ajuste sobre el costo del producto.
        public string StockActualTexto =>
            ProductoSeleccionado is null
                ? "Selecciona un producto"
                : $"Stock actual: {ProductoSeleccionado.StockActual:0.##} | Costo Promedio: {ProductoSeleccionado.CostoPromedio:C0}";

        // ---------------- MÉTODOS ----------------

        public void Buscar()
        {
            var encontrados = _productService.BuscarPorNombre(TextoBusqueda);
            ResultadosBusqueda = new ObservableCollection<Product>(encontrados);
        }

        public void RegistrarAjuste(string usuario)
        {
            if (ProductoSeleccionado is null)
            {
                MensajeResultado = "Selecciona un producto primero.";
                return;
            }

            if (CantidadAjuste <= 0)
            {
                MensajeResultado = "La cantidad debe ser mayor a cero.";
                return;
            }

            var tipo = EsAjustePositivo ? TipoMovimiento.AjustePositivo : TipoMovimiento.AjusteNegativo;

            try
            {
                // Si el usuario escribió algo en CostoUnitarioTexto, lo convertimos
                // a decimal?; si lo dejó vacío, decimal.TryParse falla y queda en
                // null - el Service interpreta null como "no toques CostoPromedio".
                decimal? costo = decimal.TryParse(CostoUnitarioTexto, out var valorParseado)
                    ? valorParseado
                    : null;

                _inventoryService.RegistrarAjuste(ProductoSeleccionado.Id, CantidadAjuste, tipo, usuario, Nota, costo);
                MensajeResultado = "Ajuste registrado correctamente.";

                int idAjustado = ProductoSeleccionado.Id;

                // Refrescamos TODA la lista (no solo ProductoSeleccionado), porque
                // la fila que se ve en el DataGrid es un objeto distinto en memoria
                // al de ProductoSeleccionado, aunque representen el mismo producto.
                // Sin este refresco, la tabla seguiría mostrando el stock viejo
                // hasta que el usuario buscara de nuevo a mano.
                ResultadosBusqueda = new ObservableCollection<Product>(_productService.ObtenerTodos());

                // Volvemos a seleccionar el mismo producto (ya con su stock y costo
                // nuevos), para que StockActualTexto de abajo también quede al día.
                ProductoSeleccionado = ResultadosBusqueda.FirstOrDefault(p => p.Id == idAjustado);

                CantidadAjuste = 0;
                CostoUnitarioTexto = string.Empty;
                Nota = string.Empty;
            }
            catch (System.Exception ex)
            {
                // Aquí llegarían los errores que ya definimos en InventoryService,
                // ej. "No se puede ajustar: el producto solo tiene X unidades..."
                //
                // ex.Message solo, muchas veces da un mensaje genérico de EF Core
                // ("An error occurred while saving the entity changes...").
                // El error REAL (de Postgres) vive en ex.InnerException - lo
                // mostramos también para poder diagnosticar bien.
                string detalle = ex.InnerException?.Message ?? "(sin detalle adicional)";
                MensajeResultado = $"Error: {ex.Message}\nDetalle: {detalle}";
            }
        }

        // ---------------- INotifyPropertyChanged ----------------
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string nombrePropiedad)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombrePropiedad));
        }
    }
}