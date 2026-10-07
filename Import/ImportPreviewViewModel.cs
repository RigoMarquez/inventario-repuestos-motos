using System;
using System.Collections.Generic;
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
        // NUEVO: para buscar/crear MotorcycleModel y asignar compatibilidades
        private readonly MotorcycleModelService _motorcycleModelService;

        public ImportPreviewViewModel(
            ProductService productService,
            SupplierService supplierService,
            PurchaseOrderService purchaseOrderService,
            PurchaseOrderAiImportService aiImportService,
            MotorcycleModelService motorcycleModelService)
        {
            _productService = productService;
            _supplierService = supplierService;
            _purchaseOrderService = purchaseOrderService;
            _aiImportService = aiImportService;
            _motorcycleModelService = motorcycleModelService;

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

        // Resumen rápido para mostrar en pantalla: cuántas se reconocieron solas.
        // NUEVO (Fase 3): si hay líneas con productos inactivos, se agrega el aviso.
        public string ResumenReconocimiento
        {
            get
            {
                string baseTexto = $"{Lineas.Count(l => l.Reconocida)} de {Lineas.Count} productos reconocidos automáticamente";
                int inactivos = LineasConProductosInactivos;
                return inactivos > 0
                    ? $"{baseTexto} · ⚠ {inactivos} con producto inactivo"
                    : baseTexto;
            }
        }

        // NUEVO (Fase 3): líneas (reconocidas) que apuntan a algún producto inactivo;
        // la View lo usa para preguntar antes de confirmar.
        public int LineasConProductosInactivos => Lineas.Count(l => l.ContieneProductoInactivo);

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
                    // Asignar Datos dispara automáticamente el llenado de
                    // ModelosCompatiblesPropuestos, a partir de lo que sugirió la IA
                    // (ver el setter de Datos en LineaPreview.cs).
                    var lineaPreview = new LineaPreview { Datos = lineaLeida };

                    // NUEVO (Fase 2): resolver el código a sus COMPONENTES.
                    // Si la referencia no tiene componentes pero sí ProductId,
                    // ObtenerComponentes devuelve 1 sintético (respaldo).
                    var componentes = _supplierService.ObtenerComponentes(
                        ProveedorSeleccionado.Id, lineaLeida.ReferenciaProveedor);

                    if (componentes is not null)
                    {
                        foreach (var c in componentes)
                        {
                            if (c.Product is null) continue;
                            lineaPreview.Componentes.Add(new ComponenteResuelto
                            {
                                Producto = c.Product,
                                UnidadesPorPaquete = c.UnidadesPorPaquete,
                                PorcentajeCosto = c.PorcentajeCosto
                            });
                        }
                    }

                    lineasTraducidas.Add(lineaPreview);
                }

                Lineas = lineasTraducidas;
                ActualizarResumen();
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
            OnPropertyChanged(nameof(LineasConProductosInactivos));
        }

        // NUEVO (Fase 2): recarga los componentes de una línea desde la BD. Se usa
        // después de guardar el paquete en el diálogo "Definir paquete".
        public void ReresolverLinea(LineaPreview linea)
        {
            if (ProveedorSeleccionado is null) return;

            var nuevas = new ObservableCollection<ComponenteResuelto>();

            var componentes = _supplierService.ObtenerComponentes(
                ProveedorSeleccionado.Id, linea.Datos.ReferenciaProveedor);

            if (componentes is not null)
            {
                foreach (var c in componentes)
                {
                    if (c.Product is null) continue;
                    nuevas.Add(new ComponenteResuelto
                    {
                        Producto = c.Product,
                        UnidadesPorPaquete = c.UnidadesPorPaquete,
                        PorcentajeCosto = c.PorcentajeCosto
                    });
                }
            }

            linea.Componentes = nuevas;   // dispara el refresco de Estado/TextoExpansion
            ActualizarResumen();
        }

        // El paso final: arma el PurchaseOrder real y lo entrega al Service que
        // ya construimos hace semanas - el mismo que usa la pantalla manual.
        // AGREGADO: después de registrar la compra, también procesa las
        // compatibilidades sugeridas/confirmadas de cada línea.
        public void ConfirmarImportacion(string usuario)
        {
            if (ProveedorSeleccionado is null || !Lineas.Any())
            {
                MensajeResultado = "No hay nada que confirmar.";
                return;
            }

            var lineasSinResolver = Lineas.Where(l => !l.Reconocida).ToList();
            if (lineasSinResolver.Any())
            {
                MensajeResultado = $"Hay {lineasSinResolver.Count} línea(s) sin producto asignado. " +
                                    "Elige un producto (o define el paquete) para cada una antes de confirmar.";
                return;
            }

            // NUEVO (Fase 2): expandir cada línea a sus componentes. El total de la
            // línea se reparte por % (residuo al último, para que sume EXACTO) y la
            // cantidad facturada se multiplica por las unidades por paquete.
            var items = new List<PurchaseOrderItem>();
            foreach (var linea in Lineas)
            {
                var componentes = linea.ComponentesFinales;
                decimal totalLinea = linea.Datos.ValorTotal;
                decimal asignado = 0;

                for (int i = 0; i < componentes.Count; i++)
                {
                    var c = componentes[i];
                    decimal factor = c.PorcentajeCosto / 100m;

                    decimal totalComponente = (i == componentes.Count - 1)
                        ? totalLinea - asignado
                        : Math.Round(totalLinea * factor, 4);
                    asignado += totalComponente;

                    items.Add(new PurchaseOrderItem
                    {
                        ProductId = c.Producto.Id,
                        Cantidad = linea.Datos.Cantidad * c.UnidadesPorPaquete,
                        PesoProrrateo = linea.Datos.Cantidad * factor,
                        ReferenciaProveedorUsada = linea.Datos.ReferenciaProveedor,
                        SubtotalFactura = Math.Round(linea.Datos.PrecioUnitarioSinDto * linea.Datos.Cantidad * factor, 4),
                        DescuentoFactura = linea.Datos.PorcentajeDescuento,
                        TotalFactura = totalComponente
                    });
                }
            }

            var orden = new PurchaseOrder
            {
                SupplierId = ProveedorSeleccionado.Id,
                Fecha = DateTime.UtcNow,
                NumeroFactura = NumeroFactura,
                Flete = Flete,
                Impuesto = Impuesto,
                RetencionFuente = RetencionFuente,
                Items = items
            };

            try
            {
                _purchaseOrderService.RegistrarCompra(orden, usuario);

                // NUEVO: por cada línea, aplicar las compatibilidades que hayan
                // quedado en ModelosCompatiblesPropuestos (sugeridas por la IA,
                // y/o ajustadas a mano por el usuario en el diálogo de edición).
                int compatibilidadesAplicadas = 0;
                foreach (var linea in Lineas)
                {
                    foreach (var modeloSugerido in linea.ModelosCompatiblesPropuestos)
                    {
                        if (string.IsNullOrWhiteSpace(modeloSugerido.Marca) || string.IsNullOrWhiteSpace(modeloSugerido.Modelo))
                            continue;   // entradas vacías o incompletas se ignoran, sin dar error

                        var modeloReal = BuscarOCrearModelo(modeloSugerido.Marca, modeloSugerido.Modelo);

                        // NUEVO (Fase 2): en un paquete, la compatibilidad se aplica
                        // a TODOS los componentes (los duplicados no fallan).
                        foreach (var componente in linea.ComponentesFinales)
                        {
                            _motorcycleModelService.AgregarCompatibilidad(componente.Producto.Id, modeloReal.Id);
                            compatibilidadesAplicadas++;
                        }
                    }
                }

                MensajeResultado = $"¡Compra importada correctamente! {orden.Items.Count} producto(s) actualizados, " +
                                    $"{compatibilidadesAplicadas} compatibilidad(es) asignada(s).";
                Lineas = new ObservableCollection<LineaPreview>();
            }
            catch (Exception ex)
            {
                string detalle = ex.InnerException?.Message ?? "(sin detalle adicional)";
                MensajeResultado = $"Error al confirmar: {ex.Message}\nDetalle: {detalle}";
            }
        }

        // Busca si ya existe un MotorcycleModel con esta Marca+Modelo (sin distinguir
        // mayúsculas/minúsculas, misma razón que ya vimos en otros Services con Postgres).
        // Si no existe, lo crea - a diferencia de crear un Product (que necesita precio,
        // categoría, etc.), un MotorcycleModel solo necesita Marca/Modelo, así que es
        // seguro crearlo automáticamente sin pedirle más datos al usuario.
        private MotorcycleModel BuscarOCrearModelo(string marca, string modelo)
        {
            var existente = _motorcycleModelService.ObtenerTodos()
                .FirstOrDefault(m => string.Equals(m.Marca, marca, StringComparison.OrdinalIgnoreCase)
                                   && string.Equals(m.Modelo, modelo, StringComparison.OrdinalIgnoreCase));

            if (existente is not null)
                return existente;

            var nuevo = new MotorcycleModel { Marca = marca, Modelo = modelo };
            _motorcycleModelService.Agregar(nuevo);
            return nuevo;
        }

        // ---------------- INotifyPropertyChanged ----------------
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string nombre) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
    }
}