using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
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

        // NumeroFactura ya NO se escribe a mano - SaleService lo genera
        // automáticamente después de guardar (basado en el Id único de la venta).
        // Dejamos la propiedad como "solo lectura" desde afuera, para poder
        // mostrarla en el recibo, pero nadie más la asigna directamente.
        private string _numeroFactura = string.Empty;
        public string NumeroFactura
        {
            get => _numeroFactura;
            private set { _numeroFactura = value; OnPropertyChanged(nameof(NumeroFactura)); }
        }

        // Lista fija de opciones para el ComboBox - no necesita campanita porque
        // nunca cambia (son los 3 valores del enum FormaPago, siempre los mismos).
        public List<FormaPago> FormasPagoDisponibles { get; } =
            Enum.GetValues(typeof(FormaPago)).Cast<FormaPago>().ToList();

        private FormaPago _formaPagoSeleccionada = FormaPago.Efectivo;
        public FormaPago FormaPagoSeleccionada
        {
            get => _formaPagoSeleccionada;
            set
            {
                _formaPagoSeleccionada = value;
                OnPropertyChanged(nameof(FormaPagoSeleccionada));
                // EsEfectivo es calculada a partir de esto, hay que avisar su cambio a mano
                OnPropertyChanged(nameof(EsEfectivo));
            }
        }

        // Propiedad calculada: solo mostramos el campo "Total Entregado" en pantalla
        // cuando la forma de pago es Efectivo (con Transferencia/Tarjeta no aplica,
        // como viste en las facturas reales - solo el ticket del supermercado en
        // efectivo mostraba "Total Entregado" y "Cambio").
        public bool EsEfectivo => FormaPagoSeleccionada == FormaPago.Efectivo;

        // Igual patrón que CostoUnitarioTexto en InventoryAdjustmentViewModel:
        // texto en vez de decimal directo, porque un TextBox vacío no convierte
        // limpio a decimal sin esto - lo parseamos nosotros mismos al usarlo.
        private string _totalEntregadoTexto = string.Empty;
        public string TotalEntregadoTexto
        {
            get => _totalEntregadoTexto;
            set { _totalEntregadoTexto = value; OnPropertyChanged(nameof(TotalEntregadoTexto)); }
        }

        // ---------------- DESCUENTO DE LA VENTA ----------------

        // Opciones del ComboBox: "Pesos" y "Porcentaje".
        public List<TipoDescuento> TiposDescuentoDisponibles { get; } =
            Enum.GetValues(typeof(TipoDescuento)).Cast<TipoDescuento>().ToList();

        private TipoDescuento _tipoDescuentoSeleccionado = TipoDescuento.Pesos;
        public TipoDescuento TipoDescuentoSeleccionado
        {
            get => _tipoDescuentoSeleccionado;
            set
            {
                if (_tipoDescuentoSeleccionado == value) return;

                _tipoDescuentoSeleccionado = value;

                // Al cambiar de modo se limpia el valor: si no, un "5000" escrito
                // en pesos se reinterpretaría como 5000%, que no es lo que nadie quiere.
                DescuentoTexto = string.Empty;

                OnPropertyChanged(nameof(TipoDescuentoSeleccionado));
                OnPropertyChanged(nameof(EsDescuentoPorcentaje));
                RecalcularTotales();
            }
        }

        public bool EsDescuentoPorcentaje => _tipoDescuentoSeleccionado == TipoDescuento.Porcentaje;

        // Texto en vez de decimal por el mismo motivo que TotalEntregadoTexto:
        // un TextBox vacío no convierte limpio a decimal. Se parsea al usarlo.
        private string _descuentoTexto = string.Empty;
        public string DescuentoTexto
        {
            get => _descuentoTexto;
            set
            {
                if (_descuentoTexto == value) return;
                _descuentoTexto = value;
                OnPropertyChanged(nameof(DescuentoTexto));
                RecalcularTotales();
            }
        }

        // Null si el texto no es un número válido (se valida al registrar).
        private decimal? ParsearDescuento()
        {
            if (string.IsNullOrWhiteSpace(_descuentoTexto)) return 0m;

            // Aceptamos coma decimal (formato colombiano) y también punto.
            string texto = _descuentoTexto.Trim().Replace(',', '.');
            return decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out var valor)
                ? valor
                : (decimal?)null;
        }

        public decimal SubtotalVenta => Items.Sum(i => i.Cantidad * i.PrecioUnitario);

        // Monto del descuento en pesos. En modo Porcentaje se recalcula solo
        // cada vez que cambia el subtotal; en modo Pesos queda fijo.
        public decimal DescuentoMonto
        {
            get
            {
                var valor = ParsearDescuento();
                if (valor is null || valor.Value <= 0) return 0m;

                if (TipoDescuentoSeleccionado == TipoDescuento.Pesos)
                    return valor.Value;

                return Math.Round(SubtotalVenta * valor.Value / 100m, 0, MidpointRounding.AwayFromZero);
            }
        }

        public bool TieneDescuento => DescuentoMonto > 0;

        // Porcentaje que se muestra en pantalla y en el recibo (siempre en %,
        // aunque el descuento se haya escrito en pesos).
        public decimal PorcentajeDescuento =>
            SubtotalVenta > 0
                ? Math.Round(DescuentoMonto / SubtotalVenta * 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;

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

        // Propiedad calculada: el total NETO que paga el cliente (subtotal - descuento).
        // Se recalcula sola cada vez que Items o el descuento cambian.
        public decimal TotalVenta => SubtotalVenta - DescuentoMonto;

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

        // Avisa a la vista que cambiaron todas las cifras calculadas.
        private void RecalcularTotales()
        {
            OnPropertyChanged(nameof(SubtotalVenta));
            OnPropertyChanged(nameof(DescuentoMonto));
            OnPropertyChanged(nameof(TieneDescuento));
            OnPropertyChanged(nameof(PorcentajeDescuento));
            OnPropertyChanged(nameof(TotalVenta));
        }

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
            EngancharItem(nuevoItem);   // NUEVO: escuchar cambios de cantidad de este item
            RecalcularTotales();   // Subtotal, descuento y total son calculados

            ProductoParaAgregar = null;
            CantidadItem = 0;
            PrecioUnitarioItem = 0;
            MensajeResultado = string.Empty;
            EsError = false;
        }

        public void QuitarItem(SaleItem item)
        {
            DesengancharItem(item);   // NUEVO: dejar de escuchar este item
            Items.Remove(item);
            RecalcularTotales();
        }

        // ---- NUEVO: edición directa de la cantidad en "Productos en esta venta" ----

        // Nos suscribimos a cada item para enterarnos si le cambian la cantidad
        // (SaleItem ya implementa INotifyPropertyChanged). Al quitar el item nos
        // desuscribimos para no dejar "campanas" colgando.
        private void EngancharItem(SaleItem item) => item.PropertyChanged += Item_PropertyChanged;
        private void DesengancharItem(SaleItem item) => item.PropertyChanged -= Item_PropertyChanged;

        // Bandera para que la corrección automática del valor no borre el mensaje
        // de error que acabamos de mostrar (ni vuelva a validar en bucle).
        private bool _ajustandoCantidad;

        private void Item_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(SaleItem.Cantidad)) return;
            if (sender is not SaleItem item) return;

            // Si venimos de corregir el valor nosotros mismos, solo avisamos que
            // el total cambió (no volvemos a validar).
            if (_ajustandoCantidad)
            {
                RecalcularTotales();
                return;
            }

            decimal? correccion = null;
            var stock = item.Product?.StockActual;

            if (item.Cantidad <= 0)
            {
                MensajeResultado = "La cantidad debe ser mayor a cero.";
                EsError = true;
                correccion = 1;
            }
            else if (item.Cantidad != decimal.Truncate(item.Cantidad))
            {
                MensajeResultado = "La cantidad debe ser un número entero.";
                EsError = true;
                correccion = decimal.Truncate(item.Cantidad);
                if (correccion <= 0) correccion = 1;
            }
            else if (stock.HasValue && item.Cantidad > stock.Value)
            {
                MensajeResultado = $"Stock insuficiente para '{item.Product!.Nombre}'. Disponible: {stock.Value}.";
                EsError = true;
                correccion = stock.Value;
            }
            else
            {
                MensajeResultado = string.Empty;
                EsError = false;
            }

            if (correccion.HasValue)
            {
                _ajustandoCantidad = true;
                item.Cantidad = correccion.Value;
                _ajustandoCantidad = false;
            }

            RecalcularTotales();
        }

        // NUEVO: se usa cuando la venta se abre desde el botón "Vender" del
        // Catálogo, con el producto ya elegido. Deja el producto precargado en
        // "Productos en esta venta" con cantidad 1 y su precio de venta por
        // defecto, para que el usuario solo ajuste la cantidad y confirme.
        // Reutiliza la misma validación de stock que AgregarItem.
        public void PrecargarProducto(Product producto)
        {
            if (producto is null) return;

            // Cuánto de este producto ya hay en la venta (normalmente 0, porque
            // cada clic en "Vender" abre una ventana de venta nueva).
            decimal yaEnVenta = Items
                .Where(i => i.ProductId == producto.Id)
                .Sum(i => i.Cantidad);

            if (producto.StockActual < yaEnVenta + 1)
            {
                MensajeResultado = $"Stock insuficiente para '{producto.Nombre}'. Disponible: {producto.StockActual}.";
                EsError = true;
                return;
            }

            var existente = Items.FirstOrDefault(i => i.ProductId == producto.Id);
            if (existente is not null)
            {
                existente.Cantidad += 1;
            }
            else
            {
                var nuevoItem = new SaleItem
                {
                    ProductId = producto.Id,
                    Product = producto,
                    Cantidad = 1,
                    PrecioUnitario = producto.PrecioVenta
                };
                Items.Add(nuevoItem);
                EngancharItem(nuevoItem);   // NUEVO: escuchar cambios de cantidad de este item
            }

            RecalcularTotales();
        }

        public void RegistrarVenta(string usuario)
        {
            if (!Items.Any())
            {
                MensajeResultado = "Agrega al menos un producto a la venta.";
                EsError = true;
                return;
            }

            // NUEVO: el usuario es obligatorio, para saber quién hizo la venta.
            if (string.IsNullOrWhiteSpace(usuario))
            {
                MensajeResultado = "Escribe quién atiende la venta (campo Usuario).";
                EsError = true;
                return;
            }

            // Validar el descuento antes de tocar el total o el stock.
            var descuentoIngresado = ParsearDescuento();
            if (descuentoIngresado is null)
            {
                MensajeResultado = "El descuento no es un número válido.";
                EsError = true;
                return;
            }

            if (descuentoIngresado.Value < 0)
            {
                MensajeResultado = "El descuento no puede ser negativo.";
                EsError = true;
                return;
            }

            if (TipoDescuentoSeleccionado == TipoDescuento.Pesos &&
                descuentoIngresado.Value != decimal.Truncate(descuentoIngresado.Value))
            {
                MensajeResultado = "El descuento en pesos debe ser un número entero.";
                EsError = true;
                return;
            }

            if (TipoDescuentoSeleccionado == TipoDescuento.Porcentaje && descuentoIngresado.Value >= 100m)
            {
                MensajeResultado = "El descuento en porcentaje debe ser menor que 100%.";
                EsError = true;
                return;
            }

            if (DescuentoMonto > 0 && DescuentoMonto >= SubtotalVenta)
            {
                MensajeResultado = "El descuento debe ser menor que el subtotal de la venta.";
                EsError = true;
                return;
            }

            // El campo de "Total Entregado" solo se toma en cuenta si la forma de
            // pago es Efectivo - con Transferencia/Tarjeta se ignora, aunque haya
            // quedado algo escrito ahí de un intento anterior.
            decimal? totalEntregado = null;
            if (FormaPagoSeleccionada == FormaPago.Efectivo)
            {
                // NUEVO: con efectivo, el recibido es obligatorio...
                if (string.IsNullOrWhiteSpace(TotalEntregadoTexto))
                {
                    MensajeResultado = "Escribe cuánto dinero recibiste (campo Recibido).";
                    EsError = true;
                    return;
                }

                if (!decimal.TryParse(TotalEntregadoTexto, out var valorParseado))
                {
                    MensajeResultado = "El valor recibido no es un número válido.";
                    EsError = true;
                    return;
                }

                // ...y no puede ser menor que el total de la venta.
                if (valorParseado < TotalVenta)
                {
                    MensajeResultado = $"Lo recibido ({valorParseado:C0}) no alcanza para cubrir el total ({TotalVenta:C0}).";
                    EsError = true;
                    return;
                }

                totalEntregado = valorParseado;
            }

            var venta = new Sale
            {
                Items = Items.ToList(),
                Descuento = DescuentoMonto,
                FormaPago = FormaPagoSeleccionada,
                TotalEntregado = totalEntregado
            };

            try
            {
                _saleService.RegistrarVenta(venta, usuario);
                MensajeResultado = venta.Descuento > 0
                    ? $"Venta registrada correctamente. N° {venta.NumeroFactura}. Total: {venta.Total:C0} (descuento {venta.PorcentajeDescuento:0.##}%)"
                    : $"Venta registrada correctamente. N° {venta.NumeroFactura}. Total: {venta.Total:C0}";
                EsError = false;

                // Guardamos la referencia ANTES de vaciar Items - el code-behind
                // de la View la usa para abrir el recibo con los datos correctos.
                UltimaVentaRegistrada = venta;

                Items = new ObservableCollection<SaleItem>();
                RecalcularTotales();
                TotalEntregadoTexto = string.Empty;
                FormaPagoSeleccionada = FormaPago.Efectivo;
                DescuentoTexto = string.Empty;
                TipoDescuentoSeleccionado = TipoDescuento.Pesos;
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