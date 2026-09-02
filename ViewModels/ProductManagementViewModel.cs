using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.ViewModels
{
    public class ProductManagementViewModel : INotifyPropertyChanged
    {
        private readonly ProductService _productService;
        private readonly CategoryService _categoryService;

        public ProductManagementViewModel(ProductService productService, CategoryService categoryService)
        {
            _productService = productService;
            _categoryService = categoryService;

            Productos = new ObservableCollection<Product>(_productService.ObtenerTodos());
            Categorias = new ObservableCollection<Category>(_categoryService.ObtenerTodos());

            // NUEVO: filtros de Categoría y Marca para la TABLA (distintos de
            // CategoriaSeleccionada, que es del FORMULARIO de crear/editar -
            // por eso estos llevan el sufijo "Filtro", para no chocar nombres).
            var todasLasCategorias = new Category { Id = -1, Nombre = "(Todas las categorías)" };
            var listaCategoriasFiltro = new ObservableCollection<Category> { todasLasCategorias };
            foreach (var c in _categoryService.ObtenerTodos())
                listaCategoriasFiltro.Add(c);
            CategoriasFiltro = listaCategoriasFiltro;
            CategoriaFiltro = todasLasCategorias;

            const string TODAS_LAS_MARCAS = "(Todas las marcas)";
            var listaMarcasFiltro = new ObservableCollection<string> { TODAS_LAS_MARCAS };
            foreach (var m in _productService.ObtenerMarcasDisponibles())
                listaMarcasFiltro.Add(m);
            MarcasFiltro = listaMarcasFiltro;
            MarcaFiltro = TODAS_LAS_MARCAS;
        }

        // ---------------- LISTA ----------------

        private ObservableCollection<Product> _productos = new();
        public ObservableCollection<Product> Productos
        {
            get => _productos;
            set { _productos = value; OnPropertyChanged(nameof(Productos)); }
        }

        public ObservableCollection<Category> Categorias { get; private set; }

        // ---------------- NUEVO: FILTROS DE LA TABLA (Categoría y Marca) ----------------

        public ObservableCollection<Category> CategoriasFiltro { get; }

        private Category? _categoriaFiltro;
        public Category? CategoriaFiltro
        {
            get => _categoriaFiltro;
            set { _categoriaFiltro = value; OnPropertyChanged(nameof(CategoriaFiltro)); }
        }

        public ObservableCollection<string> MarcasFiltro { get; }

        private string _marcaFiltro = string.Empty;
        public string MarcaFiltro
        {
            get => _marcaFiltro;
            set { _marcaFiltro = value; OnPropertyChanged(nameof(MarcaFiltro)); }
        }

        private Product? _productoSeleccionado;
        public Product? ProductoSeleccionado
        {
            get => _productoSeleccionado;
            set
            {
                _productoSeleccionado = value;
                OnPropertyChanged(nameof(ProductoSeleccionado));
                CargarFormularioDesdeSeleccion();
            }
        }

        // ---------------- CAMPOS DEL FORMULARIO ----------------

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

        private string _descripcion = string.Empty;
        public string Descripcion
        {
            get => _descripcion;
            set { _descripcion = value; OnPropertyChanged(nameof(Descripcion)); }
        }

        private Category? _categoriaSeleccionada;
        public Category? CategoriaSeleccionada
        {
            get => _categoriaSeleccionada;
            set { _categoriaSeleccionada = value; OnPropertyChanged(nameof(CategoriaSeleccionada)); }
        }

        private decimal _stockMinimo;
        public decimal StockMinimo
        {
            get => _stockMinimo;
            set { _stockMinimo = value; OnPropertyChanged(nameof(StockMinimo)); }
        }

        private decimal _precioVenta;
        public decimal PrecioVenta
        {
            get => _precioVenta;
            set { _precioVenta = value; OnPropertyChanged(nameof(PrecioVenta)); }
        }

        private bool _activo = true;
        public bool Activo
        {
            get => _activo;
            set { _activo = value; OnPropertyChanged(nameof(Activo)); }
        }

        private string _mensajeResultado = string.Empty;
        public string MensajeResultado
        {
            get => _mensajeResultado;
            set { _mensajeResultado = value; OnPropertyChanged(nameof(MensajeResultado)); }
        }

        // ---------------- MÉTODOS ----------------

        private void CargarFormularioDesdeSeleccion()
        {
            if (ProductoSeleccionado is null)
            {
                LimpiarFormulario();
                return;
            }

            Sku = ProductoSeleccionado.Sku;
            Nombre = ProductoSeleccionado.Nombre;
            Marca = ProductoSeleccionado.Marca;
            Descripcion = ProductoSeleccionado.Descripcion ?? string.Empty;
            StockMinimo = ProductoSeleccionado.StockMinimo;
            PrecioVenta = ProductoSeleccionado.PrecioVenta;
            Activo = ProductoSeleccionado.Activo;

            // Buscamos, dentro de las categorías ya cargadas, cuál corresponde
            CategoriaSeleccionada = System.Linq.Enumerable.FirstOrDefault(
                Categorias, c => c.Id == ProductoSeleccionado.CategoryId);
        }

        private void LimpiarFormulario()
        {
            Sku = string.Empty;
            Nombre = string.Empty;
            Marca = string.Empty;
            Descripcion = string.Empty;
            StockMinimo = 0;
            PrecioVenta = 0;
            Activo = true;
            CategoriaSeleccionada = null;
        }

        public void Guardar()
        {
            if (string.IsNullOrWhiteSpace(Sku) || string.IsNullOrWhiteSpace(Nombre) || string.IsNullOrWhiteSpace(Marca))
            {
                MensajeResultado = "Sku, Nombre y Marca son obligatorios.";
                return;
            }

            if (CategoriaSeleccionada is null)
            {
                MensajeResultado = "Selecciona una categoría.";
                return;
            }

            if (ProductoSeleccionado is null)
            {
                // Nota: StockActual y CostoPromedio NO se piden aquí - un producto
                // nuevo nace con stock 0 y costo 0, y esos valores solo se llenan
                // de verdad cuando entra la primera compra real (PurchaseOrderService).
                var nuevo = new Product
                {
                    Sku = Sku,
                    Nombre = Nombre,
                    Marca = Marca,
                    Descripcion = Descripcion,
                    CategoryId = CategoriaSeleccionada.Id,
                    StockActual = 0,
                    StockMinimo = StockMinimo,
                    PrecioVenta = PrecioVenta,
                    CostoPromedio = 0,
                    Activo = Activo
                };

                try
                {
                    _productService.Crear(nuevo);
                    MensajeResultado = $"Producto '{Nombre}' creado correctamente.";
                }
                catch (System.Exception ex)
                {
                    string detalle = ex.InnerException?.Message ?? "(sin detalle adicional)";
                    MensajeResultado = $"Error: {ex.Message}\nDetalle: {detalle}";
                    return;
                }
            }
            else
            {
                ProductoSeleccionado.Sku = Sku;
                ProductoSeleccionado.Nombre = Nombre;
                ProductoSeleccionado.Marca = Marca;
                ProductoSeleccionado.Descripcion = Descripcion;
                ProductoSeleccionado.CategoryId = CategoriaSeleccionada.Id;
                ProductoSeleccionado.StockMinimo = StockMinimo;
                ProductoSeleccionado.PrecioVenta = PrecioVenta;
                ProductoSeleccionado.Activo = Activo;
                // OJO: StockActual y CostoPromedio NO se tocan aquí - esos solo
                // deben cambiar a través de compras, ventas o ajustes manuales,
                // nunca editándolos directamente desde este formulario.

                _productService.Actualizar(ProductoSeleccionado);
                MensajeResultado = $"Producto '{Nombre}' actualizado correctamente.";
            }

            Productos = new ObservableCollection<Product>(_productService.ObtenerTodos());
            ProductoSeleccionado = null;
        }

        public void NuevoProducto()
        {
            ProductoSeleccionado = null;
            MensajeResultado = string.Empty;
        }

        // ---------------- CAMPO DE BÚSQUEDA ----------------

        private string _textoBusqueda = string.Empty;
        public string TextoBusqueda
        {
            get => _textoBusqueda;
            set { _textoBusqueda = value; OnPropertyChanged(nameof(TextoBusqueda)); }
        }

        // ---------------- MÉTODO DE BÚSQUEDA ----------------
        // ACTUALIZADO: ahora combina texto + CategoriaFiltro + MarcaFiltro,
        // mismo patrón de "los 3 filtros juntos" que ya usamos en el Catálogo.
        public void Buscar()
        {
            var encontrados = string.IsNullOrWhiteSpace(TextoBusqueda)
                ? _productService.ObtenerTodos()
                : _productService.BuscarPorNombre(TextoBusqueda);

            if (CategoriaFiltro is not null && CategoriaFiltro.Id != -1)
                encontrados = encontrados.Where(p => p.CategoryId == CategoriaFiltro.Id).ToList();

            if (!string.IsNullOrEmpty(MarcaFiltro) && MarcaFiltro != "(Todas las marcas)")
                encontrados = encontrados.Where(p => p.Marca == MarcaFiltro).ToList();

            // Actualizamos la colección observable con los resultados
            Productos = new ObservableCollection<Product>(encontrados);

            // Opcional: limpiar la selección actual al filtrar
            ProductoSeleccionado = null;
        }


        // ---------------- INotifyPropertyChanged ----------------
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string nombrePropiedad)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombrePropiedad));
        }
    }
}