using System.Collections.ObjectModel;
using System.ComponentModel;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.Import
{
    public class CrearProductoRapidoViewModel : INotifyPropertyChanged
    {
        private readonly ProductService _productService;
        private readonly SupplierService _supplierService;
        private readonly CategoryService _categoryService;

        // Datos que ya sabemos de la línea importada, para no pedírselos de
        // nuevo al usuario - solo se guardan, no se editan aquí.
        private readonly int _supplierId;
        private readonly string _referenciaProveedor;
        private readonly decimal _costoInicial;

        public CrearProductoRapidoViewModel(
            ProductService productService,
            SupplierService supplierService,
            CategoryService categoryService,
            int supplierId,
            string referenciaProveedor,
            string descripcionSugerida,
            decimal costoInicial)
        {
            _productService = productService;
            _supplierService = supplierService;
            _categoryService = categoryService;
            _supplierId = supplierId;
            _referenciaProveedor = referenciaProveedor;
            _costoInicial = costoInicial;

            Categorias = new ObservableCollection<Category>(_categoryService.ObtenerTodos());

            // Sugerencias iniciales, para que el usuario tenga menos que escribir -
            // siguen siendo 100% editables antes de crear.
            Nombre = descripcionSugerida;
            Sku = referenciaProveedor;   // punto de partida razonable, editable
        }

        public ObservableCollection<Category> Categorias { get; }

        private string _sku = string.Empty;
        public string Sku
        {
            get => _sku;
            set { _sku = value; OnPropertyChanged(nameof(Sku)); }
        }

        private string _nombre = string.Empty;
        public string Nombre
        {
            get => _nombre;
            set { _nombre = value; OnPropertyChanged(nameof(Nombre)); }
        }

        private string _marca = string.Empty;
        public string Marca
        {
            get => _marca;
            set { _marca = value; OnPropertyChanged(nameof(Marca)); }
        }

        private Category? _categoriaSeleccionada;
        public Category? CategoriaSeleccionada
        {
            get => _categoriaSeleccionada;
            set { _categoriaSeleccionada = value; OnPropertyChanged(nameof(CategoriaSeleccionada)); }
        }

        private decimal _precioVenta;
        public decimal PrecioVenta
        {
            get => _precioVenta;
            set { _precioVenta = value; OnPropertyChanged(nameof(PrecioVenta)); }
        }

        private string _mensajeResultado = string.Empty;
        public string MensajeResultado
        {
            get => _mensajeResultado;
            set { _mensajeResultado = value; OnPropertyChanged(nameof(MensajeResultado)); }
        }

        // El producto que efectivamente se creó - la View lo usa para saber
        // que todo salió bien y cerrar el diálogo.
        public Product? ProductoCreado { get; private set; }

        public bool CrearYVincular()
        {
            if (string.IsNullOrWhiteSpace(Sku) || string.IsNullOrWhiteSpace(Nombre) || string.IsNullOrWhiteSpace(Marca))
            {
                MensajeResultado = "Sku, Nombre y Marca son obligatorios.";
                return false;
            }

            if (CategoriaSeleccionada is null)
            {
                MensajeResultado = "Selecciona una categoría.";
                return false;
            }

            var nuevoProducto = new Product
            {
                Sku = Sku,
                Nombre = Nombre,
                Marca = Marca,
                CategoryId = CategoriaSeleccionada.Id,
                StockActual = 0,
                StockMinimo = 0,
                PrecioVenta = PrecioVenta,
                CostoPromedio = 0,
                Activo = true
            };

            try
            {
                _productService.Crear(nuevoProducto);

                // Aquí está la pieza que cierra el círculo: registrar la
                // equivalencia para que la PRÓXIMA vez que importes de este
                // proveedor con este mismo código, se reconozca solo.
                _supplierService.AgregarReferencia(nuevoProducto.Id, _supplierId, _referenciaProveedor, _costoInicial);

                ProductoCreado = nuevoProducto;
                MensajeResultado = "Producto creado y vinculado correctamente.";
                return true;
            }
            catch (System.Exception ex)
            {
                string detalle = ex.InnerException?.Message ?? "(sin detalle adicional)";
                MensajeResultado = $"Error: {ex.Message}\nDetalle: {detalle}";
                return false;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string nombre) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
    }
}
