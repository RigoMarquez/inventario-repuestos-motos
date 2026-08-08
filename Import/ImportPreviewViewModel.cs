using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.Import
{
    public class ImportPreviewViewModel : INotifyPropertyChanged
    {
        private readonly ProductService _productService;
        private readonly SupplierService _supplierService;
        private readonly PurchaseOrderService _purchaseOrderService;
        private readonly PurchaseOrderAiImportService _aiImportService;

        public ImportPreviewViewModel(
            ProductService productService,
            SupplierService supplierService,
            PurchaseOrderService purchaseOrderService,
            PurchaseOrderAiImportService aiImportService)
        {
            _productService = productService;
            _supplierService = supplierService;
            _purchaseOrderService = purchaseOrderService;
            _aiImportService = aiImportService;

            Proveedores = new ObservableCollection<Supplier>(_supplierService.ObtenerTodos());
            TodosLosProductos = new ObservableCollection<Product>(_productService.ObtenerTodos());
        }

        // ---------------- SELECCIÓN INICIAL ----------------

        public ObservableCollection<Supplier> Proveedores { get; }

        private Supplier? _proveedorSeleccionado;
        public Supplier? ProveedorSeleccionado
        {
            get => _proveedorSeleccionado;
            set { _proveedorSeleccionado = value; OnPropertyChanged(nameof(ProveedorSeleccionado)); }
        }

        private string _rutaArchivo = string.Empty;
        public string RutaArchivo
        {
            get => _rutaArchivo;
            set { _rutaArchivo = value; OnPropertyChanged(nameof(RutaArchivo)); }
        }

        // ---------------- DATOS LEÍDOS (CABECERA, EDITABLES ANTES DE CONFIRMAR) ----------------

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

        private decimal _impuesto;
        public decimal Impuesto
        {
            get => _impuesto;
            set { _impuesto = value; OnPropertyChanged(nameof(Impuesto)); }
        }

        private decimal _retencionFuente;
        public decimal RetencionFuente
        {
            get => _retencionFuente;
            set { _retencionFuente = value; OnPropertyChanged(nameof(RetencionFuente)); }
        }

        // ---------------- LAS LÍNEAS, YA "TRADUCIDAS" ----------------

        private ObservableCollection<LineaPreview> _lineas = new();
        public ObservableCollection<LineaPreview> Lineas
        {
            get => _lineas;
            set { _lineas = value; OnPropertyChanged(nameof(Lineas)); }
        }

        // Para el ComboBox de selección manual, cuando una línea no se reconoce sola
        public ObservableCollection<Product> TodosLosProductos { get; }

        // Resumen rápido para mostrar en pantalla: cuántas se reconocieron solas
        public string ResumenReconocimiento =>
            $"{Lineas.Count(l => l.ProductoFinal is not null)} de {Lineas.Count} productos reconocidos automáticamente";

        private string _mensajeResultado = string.Empty;
        public string MensajeResultado
        {
            get => _mensajeResultado;
            set { _mensajeResultado = value; OnPropertyChanged(nameof(MensajeResultado)); }
        }

        private bool _cargando;
        public bool Cargando
        {
            get => _cargando;
            set { _cargando = value; OnPropertyChanged(nameof(Cargando)); }
        }

        // ---------------- MÉTODOS ----------------

        // El método principal: lee el PDF con la IA, y por cada línea intenta
        // traducirla a un producto real usando la tabla de equivalencias que
        // ya construimos hace varias semanas (SupplierService.BuscarPorReferencia).
        public async Task ImportarAsync()
        {
            if (ProveedorSeleccionado is null)
            {
                MensajeResultado = "Selecciona un proveedor primero.";
                return;
            }

            if (string.IsNullOrWhiteSpace(RutaArchivo))
            {
                MensajeResultado = "Selecciona un archivo PDF primero.";
                return;
            }

            Cargando = true;
            MensajeResultado = string.Empty;

            try
            {
                var factura = await _aiImportService.LeerFacturaAsync(RutaArchivo);

                NumeroFactura = factura.NumeroFactura;
                Flete = factura.Flete;
                Impuesto = factura.Impuesto;
                RetencionFuente = factura.RetencionFuente;

                var lineasTraducidas = new ObservableCollection<LineaPreview>();

                foreach (var lineaLeida in factura.Lineas)
                {
                    var referencia = _supplierService.BuscarPorReferencia(
                        ProveedorSeleccionado.Id, lineaLeida.ReferenciaProveedor);

                    lineasTraducidas.Add(new LineaPreview
                    {
                        Datos = lineaLeida,
                        ProductoReconocido = referencia?.Product
                    });
                }

                Lineas = lineasTraducidas;
                OnPropertyChanged(nameof(ResumenReconocimiento));
                MensajeResultado = $"Lectura completa. {ResumenReconocimiento}.";
            }
            catch (Exception ex)
            {
                MensajeResultado = $"Error leyendo el archivo: {ex.Message}";
            }
            finally
            {
                Cargando = false;
            }
        }

        // Se llama cada vez que el usuario elige un producto manual en el ComboBox
        // de una línea no reconocida - solo refresca el resumen de arriba.
        public void ActualizarResumen()
        {
            OnPropertyChanged(nameof(ResumenReconocimiento));
        }

        // El paso final: arma el PurchaseOrder real y lo entrega al Service que
        // ya construimos hace semanas - el mismo que usa la pantalla manual.
        public void ConfirmarImportacion(string usuario)
        {
            if (ProveedorSeleccionado is null || !Lineas.Any())
            {
                MensajeResultado = "No hay nada que confirmar.";
                return;
            }

            var lineasSinResolver = Lineas.Where(l => l.ProductoFinal is null).ToList();
            if (lineasSinResolver.Any())
            {
                MensajeResultado = $"Hay {lineasSinResolver.Count} línea(s) sin producto asignado. " +
                                    "Elige un producto para cada una (o quítalas) antes de confirmar.";
                return;
            }

            var orden = new PurchaseOrder
            {
                SupplierId = ProveedorSeleccionado.Id,
                Fecha = DateTime.UtcNow,
                NumeroFactura = NumeroFactura,
                Flete = Flete,
                Impuesto = Impuesto,
                RetencionFuente = RetencionFuente,
                Items = Lineas.Select(l => new PurchaseOrderItem
                {
                    ProductId = l.ProductoFinal!.Id,
                    Cantidad = l.Datos.Cantidad,
                    ReferenciaProveedorUsada = l.Datos.ReferenciaProveedor,
                    SubtotalFactura = l.Datos.PrecioUnitarioSinDto * l.Datos.Cantidad,
                    DescuentoFactura = l.Datos.PorcentajeDescuento,
                    TotalFactura = l.Datos.ValorTotal
                }).ToList()
            };

            try
            {
                _purchaseOrderService.RegistrarCompra(orden, usuario);
                MensajeResultado = $"¡Compra importada correctamente! {orden.Items.Count} producto(s) actualizados.";
                Lineas = new ObservableCollection<LineaPreview>();
            }
            catch (Exception ex)
            {
                string detalle = ex.InnerException?.Message ?? "(sin detalle adicional)";
                MensajeResultado = $"Error al confirmar: {ex.Message}\nDetalle: {detalle}";
            }
        }

        // ---------------- INotifyPropertyChanged ----------------
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string nombre) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
    }
}
