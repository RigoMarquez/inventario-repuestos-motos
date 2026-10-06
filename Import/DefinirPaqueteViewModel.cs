using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.Import
{
    // NUEVO (Fase 2): ViewModel del diálogo "Definir paquete".
    // Define (o edita) cómo un código del proveedor se parte en componentes.
    public class DefinirPaqueteViewModel : INotifyPropertyChanged
    {
        private readonly SupplierService _supplierService;
        private readonly int _supplierId;
        private readonly string _referenciaProveedor;

        public DefinirPaqueteViewModel(SupplierService supplierService, ProductService productService,
                                       Supplier proveedor, string referenciaProveedor, string descripcion)
        {
            _supplierService = supplierService;
            _supplierId = proveedor.Id;
            _referenciaProveedor = referenciaProveedor;

            ProveedorNombre = proveedor.Nombre;
            Referencia = referenciaProveedor;
            Descripcion = descripcion;

            Productos = new ObservableCollection<Product>(productService.ObtenerTodos());

            // Si el código ya está definido, cargamos sus componentes para editarlos.
            var existentes = supplierService.ObtenerComponentes(_supplierId, referenciaProveedor);
            if (existentes is not null && existentes.Any(c => c.Product is not null))
            {
                foreach (var c in existentes)
                {
                    if (c.Product is null) continue;
                    Componentes.Add(new ComponenteEditable
                    {
                        Producto = Productos.FirstOrDefault(p => p.Id == c.Product.Id) ?? c.Product,
                        UnidadesPorPaquete = c.UnidadesPorPaquete,
                        PorcentajeCosto = c.PorcentajeCosto
                    });
                }
            }
            else
            {
                // Código nuevo: una fila en blanco para empezar.
                Componentes.Add(new ComponenteEditable { UnidadesPorPaquete = 1, PorcentajeCosto = 100 });
            }
        }

        public string ProveedorNombre { get; }
        public string Referencia { get; }
        public string Descripcion { get; }

        // Productos disponibles para elegir en los desplegables.
        public ObservableCollection<Product> Productos { get; }

        public ObservableCollection<ComponenteEditable> Componentes { get; } = new();

        private string _mensajeResultado = string.Empty;
        public string MensajeResultado
        {
            get => _mensajeResultado;
            set { _mensajeResultado = value; OnPropertyChanged(nameof(MensajeResultado)); }
        }

        private bool _esError;
        public bool EsError
        {
            get => _esError;
            set { _esError = value; OnPropertyChanged(nameof(EsError)); }
        }

        // Lo usa la View para saber si debe cerrar con éxito.
        public bool GuardadoOk { get; private set; }

        // ---------------- MÉTODOS ----------------

        public void AgregarComponente()
        {
            Componentes.Add(new ComponenteEditable { UnidadesPorPaquete = 1, PorcentajeCosto = 0 });
        }

        public void QuitarComponente(ComponenteEditable componente)
        {
            // Siempre debe quedar al menos uno.
            if (Componentes.Count <= 1) return;
            Componentes.Remove(componente);
        }

        // Reparte el costo en partes iguales (con el residuo al último).
        public void Repartir50_50()
        {
            AsignarPorcentajesIguales();
            MensajeResultado = "Porcentajes repartidos en partes iguales.";
            EsError = false;
        }

        // Reparte el costo según el precio de venta de cada producto.
        // Si algún producto no tiene precio (> 0), avisa y deja 50/50.
        public void RepartirSegunPrecioVenta()
        {
            if (Componentes.Any(c => c.Producto is null))
            {
                MensajeResultado = "Elige primero el producto de todos los componentes.";
                EsError = true;
                return;
            }

            if (Componentes.Any(c => c.Producto!.PrecioVenta <= 0))
            {
                MensajeResultado = "Hay productos con precio en 0; se usó 50/50 en vez de repartir.";
                EsError = true;
                AsignarPorcentajesIguales();
                return;
            }

            decimal sumaPrecios = Componentes.Sum(c => c.Producto!.PrecioVenta);

            decimal acumulado = 0;
            for (int i = 0; i < Componentes.Count; i++)
            {
                decimal pct = (i == Componentes.Count - 1)
                    ? 100m - acumulado
                    : Math.Round(Componentes[i].Producto!.PrecioVenta / sumaPrecios * 100m, 4);
                Componentes[i].PorcentajeCosto = pct;
                acumulado += pct;
            }

            MensajeResultado = "Porcentajes repartidos según el precio de venta.";
            EsError = false;
        }

        public bool Guardar()
        {
            if (Componentes.Count == 0)
            {
                MensajeResultado = "Agrega al menos un componente.";
                EsError = true;
                return false;
            }

            if (Componentes.Any(c => c.Producto is null))
            {
                MensajeResultado = "Falta elegir el producto en una o más filas.";
                EsError = true;
                return false;
            }

            if (Componentes.Any(c => c.UnidadesPorPaquete <= 0))
            {
                MensajeResultado = "Las unidades por paquete deben ser mayores a cero.";
                EsError = true;
                return false;
            }

            var ids = Componentes.Select(c => c.Producto!.Id).ToList();
            if (ids.Count != ids.Distinct().Count())
            {
                MensajeResultado = "Hay un producto repetido en el paquete; cada producto debe aparecer una sola vez.";
                EsError = true;
                return false;
            }

            // Redondear a 4 decimales y validar que sumen 100.
            foreach (var c in Componentes)
                c.PorcentajeCosto = Math.Round(c.PorcentajeCosto, 4);

            decimal suma = Componentes.Sum(c => c.PorcentajeCosto);
            if (Math.Abs(suma - 100m) > 0.01m)
            {
                MensajeResultado = $"Los porcentajes deben sumar 100. Ahora suman {suma:0.####}.";
                EsError = true;
                return false;
            }

            // Ajustar el último por el residuo de redondeo (que sumen EXACTO 100).
            decimal acumulado = 0;
            for (int i = 0; i < Componentes.Count - 1; i++)
                acumulado += Componentes[i].PorcentajeCosto;
            Componentes[Componentes.Count - 1].PorcentajeCosto = 100m - acumulado;

            try
            {
                var componentes = Componentes.Select(c => new SupplierProductReferenceComponent
                {
                    ProductId = c.Producto!.Id,
                    UnidadesPorPaquete = c.UnidadesPorPaquete,
                    PorcentajeCosto = c.PorcentajeCosto
                }).ToList();

                _supplierService.GuardarPaquete(_supplierId, _referenciaProveedor, componentes);

                GuardadoOk = true;
                MensajeResultado = "Paquete guardado correctamente.";
                EsError = false;
                return true;
            }
            catch (Exception ex)
            {
                string detalle = ex.InnerException?.Message ?? "(sin detalle adicional)";
                MensajeResultado = $"Error al guardar: {ex.Message}\nDetalle: {detalle}";
                EsError = true;
                return false;
            }
        }

        // ---------------- AUXILIARES ----------------

        private void AsignarPorcentajesIguales()
        {
            decimal acumulado = 0;
            for (int i = 0; i < Componentes.Count; i++)
            {
                decimal pct = (i == Componentes.Count - 1)
                    ? 100m - acumulado
                    : Math.Round(100m / Componentes.Count, 4);
                Componentes[i].PorcentajeCosto = pct;
                acumulado += pct;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string nombre) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
    }

    // Fila editable del diálogo.
    public class ComponenteEditable : INotifyPropertyChanged
    {
        private Product? _producto;
        public Product? Producto
        {
            get => _producto;
            set { _producto = value; OnPropertyChanged(nameof(Producto)); }
        }

        private decimal _unidadesPorPaquete = 1;
        public decimal UnidadesPorPaquete
        {
            get => _unidadesPorPaquete;
            set { _unidadesPorPaquete = value; OnPropertyChanged(nameof(UnidadesPorPaquete)); }
        }

        private decimal _porcentajeCosto = 100;
        public decimal PorcentajeCosto
        {
            get => _porcentajeCosto;
            set { _porcentajeCosto = value; OnPropertyChanged(nameof(PorcentajeCosto)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string nombre) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
    }
}
