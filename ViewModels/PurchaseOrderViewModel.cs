using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.ViewModels
{
    public class PurchaseOrderViewModel : INotifyPropertyChanged
    {
        private readonly ProductService _productService;
        private readonly SupplierService _supplierService;
        private readonly PurchaseOrderService _purchaseOrderService;

        public PurchaseOrderViewModel(ProductService productService, SupplierService supplierService, PurchaseOrderService purchaseOrderService)
        {
            _productService = productService;
            _supplierService = supplierService;
            _purchaseOrderService = purchaseOrderService;

            Proveedores = new ObservableCollection<Supplier>(_supplierService.ObtenerTodos());
            // NUEVO: el DatePicker muestra una fecha LOCAL (hoy). Al guardar se
            // convierte a UTC (ver RegistrarCompra); antes se usaba UtcNow, que
            // de noche ya era el día siguiente y el DatePicker mostraba mañana.
            Fecha = DateTime.Today;

            // Al abrir la pantalla, mostramos el catálogo completo de una vez
            // (sin esperar a que el usuario escriba algo primero)
            ResultadosBusquedaProducto = new ObservableCollection<Product>(_productService.ObtenerTodos());

        }

        // ---------------- CABECERA DEL PEDIDO ----------------

        public ObservableCollection<Supplier> Proveedores { get; }

        private Supplier? _proveedorSeleccionado;
        public Supplier? ProveedorSeleccionado
        {
            get => _proveedorSeleccionado;
            set { _proveedorSeleccionado = value; OnPropertyChanged(nameof(ProveedorSeleccionado)); }
        }

        private DateTime _fecha;
        public DateTime Fecha
        {
            get => _fecha;
            set { _fecha = value; OnPropertyChanged(nameof(Fecha)); }
        }

        private string _numeroFactura = string.Empty;
        public string NumeroFactura
        {
            get => _numeroFactura;
            set { _numeroFactura = value; OnPropertyChanged(nameof(NumeroFactura)); }
        }

        private decimal _flete;
        public decimal Flete
        {
            get => _flete;
            set { _flete = value; OnPropertyChanged(nameof(Flete)); }
        }

        private decimal _otrosGastos;
        public decimal OtrosGastos
        {
            get => _otrosGastos;
            set { _otrosGastos = value; OnPropertyChanged(nameof(OtrosGastos)); }
        }

        private decimal _descuento;
        public decimal Descuento
        {
            get => _descuento;
            set { _descuento = value; OnPropertyChanged(nameof(Descuento)); }
        }

        private decimal _impuesto;
        public decimal Impuesto
        {
            get => _impuesto;
            set { _impuesto = value; OnPropertyChanged(nameof(Impuesto)); }
        }

        private decimal _impuestoConsumo;
        public decimal ImpuestoConsumo
        {
            get => _impuestoConsumo;
            set { _impuestoConsumo = value; OnPropertyChanged(nameof(ImpuestoConsumo)); }
        }

        private decimal _retencionFuente;
        public decimal RetencionFuente
        {
            get => _retencionFuente;
            set { _retencionFuente = value; OnPropertyChanged(nameof(RetencionFuente)); }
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
            set { _productoParaAgregar = value; OnPropertyChanged(nameof(ProductoParaAgregar)); }
        }

        // ---------------- DATOS DEL ITEM QUE SE ESTÁ ARMANDO (antes de agregarlo a la lista) ----------------

        private decimal _cantidadItem;
        public decimal CantidadItem
        {
            get => _cantidadItem;
            set { _cantidadItem = value; OnPropertyChanged(nameof(CantidadItem)); }
        }

        private decimal _subtotalFacturaItem;
        public decimal SubtotalFacturaItem
        {
            get => _subtotalFacturaItem;
            set { _subtotalFacturaItem = value; OnPropertyChanged(nameof(SubtotalFacturaItem)); }
        }

        private decimal _descuentoFacturaItem;
        public decimal DescuentoFacturaItem
        {
            get => _descuentoFacturaItem;
            set { _descuentoFacturaItem = value; OnPropertyChanged(nameof(DescuentoFacturaItem)); }
        }

        private decimal _totalFacturaItem;
        public decimal TotalFacturaItem
        {
            get => _totalFacturaItem;
            set { _totalFacturaItem = value; OnPropertyChanged(nameof(TotalFacturaItem)); }
        }

        private string _referenciaProveedorUsadaItem = string.Empty;
        public string ReferenciaProveedorUsadaItem
        {
            get => _referenciaProveedorUsadaItem;
            set { _referenciaProveedorUsadaItem = value; OnPropertyChanged(nameof(ReferenciaProveedorUsadaItem)); }
        }

        // ---------------- LA LISTA DE ITEMS YA AGREGADOS AL PEDIDO ----------------

        private ObservableCollection<PurchaseOrderItem> _items = new();
        public ObservableCollection<PurchaseOrderItem> Items
        {
            get => _items;
            set { _items = value; OnPropertyChanged(nameof(Items)); }
        }

        private string _mensajeResultado = string.Empty;
        public string MensajeResultado
        {
            get => _mensajeResultado;
            set { _mensajeResultado = value; OnPropertyChanged(nameof(MensajeResultado)); }
        }

        // ---------------- MÉTODOS ----------------

        public void BuscarProducto()
        {
            var encontrados = _productService.BuscarPorNombre(TextoBusquedaProducto);
            ResultadosBusquedaProducto = new ObservableCollection<Product>(encontrados);
        }

        // Agrega el item que se está armando a la lista visible del pedido.
        // Todavía NO toca la base de datos - eso solo pasa al final, con RegistrarCompra.
        public void AgregarItem()
        {
            if (ProductoParaAgregar is null)
            {
                MensajeResultado = "Selecciona un producto para agregar.";
                return;
            }

            if (CantidadItem <= 0)
            {
                MensajeResultado = "La cantidad debe ser mayor a cero.";
                return;
            }

            if (TotalFacturaItem <= 0)
            {
                MensajeResultado = "El total de la línea debe ser mayor que 0.";
                return;
            }

            var nuevoItem = new PurchaseOrderItem
            {
                ProductId = ProductoParaAgregar.Id,
                Product = ProductoParaAgregar,   // así el DataGrid puede mostrar el Nombre directamente
                Cantidad = CantidadItem,
                SubtotalFactura = SubtotalFacturaItem,
                DescuentoFactura = DescuentoFacturaItem,
                TotalFactura = TotalFacturaItem,
                ReferenciaProveedorUsada = ReferenciaProveedorUsadaItem
            };

            Items.Add(nuevoItem);   // ObservableCollection: esto SÍ avisa solo, sin necesitar reasignar Items completo

            // Limpiar los campos del "formulario de item" para el siguiente producto
            ProductoParaAgregar = null;
            CantidadItem = 0;
            SubtotalFacturaItem = 0;
            DescuentoFacturaItem = 0;
            TotalFacturaItem = 0;
            ReferenciaProveedorUsadaItem = string.Empty;
            MensajeResultado = string.Empty;
        }

        public void QuitarItem(PurchaseOrderItem item)
        {
            Items.Remove(item);
        }

        // El método final: arma el PurchaseOrder completo y se lo entrega al Service,
        // que hace todo el trabajo pesado (prorrateo, costo promedio, stock, movimientos).
        public void RegistrarCompra(string usuario)
        {
            if (ProveedorSeleccionado is null)
            {
                MensajeResultado = "Selecciona un proveedor.";
                return;
            }

            if (!Items.Any())
            {
                MensajeResultado = "Agrega al menos un producto al pedido.";
                return;
            }

            var orden = new PurchaseOrder
            {
                SupplierId = ProveedorSeleccionado.Id,
                // NUEVO: Npgsql solo acepta DateTime en UTC para 'timestamp with
                // time zone'. La fecha que elige el usuario es local, así que la
                // convertimos antes de guardar. (También arregla el fallo que
                // ocurría al cambiar la fecha a mano en el DatePicker.)
                Fecha = DateTime.SpecifyKind(Fecha.Date, DateTimeKind.Local).ToUniversalTime(),
                NumeroFactura = NumeroFactura,
                Flete = Flete,
                OtrosGastos = OtrosGastos,
                Descuento = Descuento,
                Impuesto = Impuesto,
                ImpuestoConsumo = ImpuestoConsumo,
                RetencionFuente = RetencionFuente,
                Items = Items.ToList()
            };

            try
            {
                _purchaseOrderService.RegistrarCompra(orden, usuario);
                MensajeResultado = $"Compra registrada correctamente. {Items.Count} producto(s) actualizados.";

                // Limpiar todo el formulario para un pedido nuevo
                Items = new ObservableCollection<PurchaseOrderItem>();
                NumeroFactura = string.Empty;
                Flete = 0; OtrosGastos = 0; Descuento = 0; Impuesto = 0; ImpuestoConsumo = 0; RetencionFuente = 0;
                ProveedorSeleccionado = null;
            }
            catch (Exception ex)
            {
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
