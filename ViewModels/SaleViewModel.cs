using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.ViewModels
{
    public class SaleViewModel : INotifyPropertyChanged
    {
        private readonly ProductService _productService;
        private readonly SaleService _saleService;

        public SaleViewModel(ProductService productService, SaleService saleService)
        {
            _productService = productService;
            _saleService = saleService;

            // Cargar el catálogo completo al abrir, para no depender de que el
            // usuario busque algo primero antes de ver cualquier producto.
            ResultadosBusquedaProducto = new ObservableCollection<Product>(_productService.ObtenerTodos());
        }

        // ---------------- CABECERA DE LA VENTA ----------------

        private string _numeroFactura = string.Empty;
        public string NumeroFactura
        {
            get => _numeroFactura;
            set { _numeroFactura = value; OnPropertyChanged(nameof(NumeroFactura)); }
        }

        // ---------------- BÚSQUEDA DE PRODUCTO PARA AGREGAR UN ITEM ----------------

        private string _textoBusquedaProducto = string.Empty;
        public string TextoBusquedaProducto
        {
            get => _textoBusquedaProducto;
            set { _textoBusquedaProducto = value; OnPropertyChanged(nameof(TextoBusquedaProducto)); }
        }

        private ObservableCollection<Product> _resultadosBusquedaProducto = new();
        public ObservableCollection<Product> ResultadosBusquedaProducto
        {
            get => _resultadosBusquedaProducto;
            set { _resultadosBusquedaProducto = value; OnPropertyChanged(nameof(ResultadosBusquedaProducto)); }
        }

        private Product? _productoParaAgregar;
        public Product? ProductoParaAgregar
        {
            get => _productoParaAgregar;
            set
            {
                _productoParaAgregar = value;
                OnPropertyChanged(nameof(ProductoParaAgregar));

                // Sugerencia automática: cuando seleccionas un producto, se propone
                // su PrecioVenta ya guardado como punto de partida - pero el campo
                // sigue siendo editable, por si quieres cobrar distinto en esta venta puntual.
                if (_productoParaAgregar is not null)
                    PrecioUnitarioItem = _productoParaAgregar.PrecioVenta;
            }
        }

        private decimal _cantidadItem;
        public decimal CantidadItem
        {
            get => _cantidadItem;
            set { _cantidadItem = value; OnPropertyChanged(nameof(CantidadItem)); }
        }

        private decimal _precioUnitarioItem;
        public decimal PrecioUnitarioItem
        {
            get => _precioUnitarioItem;
            set { _precioUnitarioItem = value; OnPropertyChanged(nameof(PrecioUnitarioItem)); }
        }

        // ---------------- LA LISTA DE ITEMS YA AGREGADOS A LA VENTA ----------------

        private ObservableCollection<SaleItem> _items = new();
        public ObservableCollection<SaleItem> Items
        {
            get => _items;
            set { _items = value; OnPropertyChanged(nameof(Items)); }
        }

        // Propiedad calculada: el total de la venta, sumando lo que ya está en Items.
        // Se recalcula sola cada vez que Items cambia (ver AgregarItem/QuitarItem).
        public decimal TotalVenta => Items.Sum(i => i.Cantidad * i.PrecioUnitario);

        private string _mensajeResultado = string.Empty;
        public string MensajeResultado
        {
            get => _mensajeResultado;
            set { _mensajeResultado = value; OnPropertyChanged(nameof(MensajeResultado)); }
        }

        // Para que la View pueda pintar el mensaje de rojo (error) o verde (éxito)
        private bool _esError;
        public bool EsError
        {
            get => _esError;
            set { _esError = value; OnPropertyChanged(nameof(EsError)); }
        }

        // ---------------- MÉTODOS ----------------

        public void BuscarProducto()
        {
            var encontrados = _productService.BuscarPorNombre(TextoBusquedaProducto);
            ResultadosBusquedaProducto = new ObservableCollection<Product>(encontrados);
        }

        public void AgregarItem()
        {
            if (ProductoParaAgregar is null)
            {
                MensajeResultado = "Selecciona un producto para agregar.";
                EsError = true;
                return;
            }

            if (CantidadItem <= 0)
            {
                MensajeResultado = "La cantidad debe ser mayor a cero.";
                EsError = true;
                return;
            }

            if (CantidadItem > ProductoParaAgregar.StockActual)
            {
                MensajeResultado = $"Stock insuficiente. Disponible: {ProductoParaAgregar.StockActual}";
                EsError = true;
                return;
            }

            var nuevoItem = new SaleItem
            {
                ProductId = ProductoParaAgregar.Id,
                Product = ProductoParaAgregar,
                Cantidad = CantidadItem,
                PrecioUnitario = PrecioUnitarioItem
            };

            Items.Add(nuevoItem);
            OnPropertyChanged(nameof(TotalVenta));   // TotalVenta es calculada, hay que avisar su cambio a mano

            ProductoParaAgregar = null;
            CantidadItem = 0;
            PrecioUnitarioItem = 0;
            MensajeResultado = string.Empty;
            EsError = false;
        }

        public void QuitarItem(SaleItem item)
        {
            Items.Remove(item);
            OnPropertyChanged(nameof(TotalVenta));
        }

        public void RegistrarVenta(string usuario)
        {
            if (!Items.Any())
            {
                MensajeResultado = "Agrega al menos un producto a la venta.";
                EsError = true;
                return;
            }

            var venta = new Sale
            {
                NumeroFactura = NumeroFactura,
                Items = Items.ToList()
            };

            try
            {
                _saleService.RegistrarVenta(venta, usuario);
                MensajeResultado = $"Venta registrada correctamente. Total: {venta.Total:C0}";
                EsError = false;

                // Guardamos la referencia ANTES de vaciar Items - el code-behind
                // de la View la usa para abrir el recibo con los datos correctos.
                UltimaVentaRegistrada = venta;

                Items = new ObservableCollection<SaleItem>();
                OnPropertyChanged(nameof(TotalVenta));
                NumeroFactura = string.Empty;
            }
            catch (Exception ex)
            {
                string detalle = ex.InnerException?.Message ?? "(sin detalle adicional)";
                MensajeResultado = $"Error: {ex.Message}\nDetalle: {detalle}";
                EsError = true;
                UltimaVentaRegistrada = null;
            }
        }

        // La última venta que se registró con éxito (null si todavía no hay
        // ninguna, o si la última intentada falló). El code-behind de SaleView
        // la usa para saber si debe abrir el recibo.
        public Sale? UltimaVentaRegistrada { get; private set; }

        // ---------------- INotifyPropertyChanged ----------------
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string nombrePropiedad)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombrePropiedad));
        }
    }
}
