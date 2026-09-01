using System.Collections.ObjectModel;
using System.ComponentModel;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.ViewModels
{
    public class CompatibilityManagementViewModel : INotifyPropertyChanged
    {
        private readonly ProductService _productService;
        private readonly MotorcycleModelService _motorcycleModelService;

        public CompatibilityManagementViewModel(ProductService productService, MotorcycleModelService motorcycleModelService)
        {
            _productService = productService;
            _motorcycleModelService = motorcycleModelService;

            TodosLosModelos = new ObservableCollection<MotorcycleModel>(_motorcycleModelService.ObtenerTodos());

            // Al abrir la pantalla, mostramos el catálogo completo de una vez
            // (sin esperar a que el usuario escriba algo primero)
            ResultadosBusquedaProducto = new ObservableCollection<Product>(_productService.ObtenerTodos());

        }

        // ---------------- BÚSQUEDA DE PRODUCTO ----------------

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

        private Product? _productoSeleccionado;
        public Product? ProductoSeleccionado
        {
            get => _productoSeleccionado;
            set
            {
                _productoSeleccionado = value;
                OnPropertyChanged(nameof(ProductoSeleccionado));
                CargarCompatibilidadesActuales();
            }
        }

        // ---------------- COMPATIBILIDADES DEL PRODUCTO SELECCIONADO ----------------

        private ObservableCollection<ProductCompatibility> _compatibilidadesActuales = new();
        public ObservableCollection<ProductCompatibility> CompatibilidadesActuales
        {
            get => _compatibilidadesActuales;
            set { _compatibilidadesActuales = value; OnPropertyChanged(nameof(CompatibilidadesActuales)); }
        }

        // Todos los modelos de moto que existen, para elegir cuál agregar como compatible
        public ObservableCollection<MotorcycleModel> TodosLosModelos { get; private set; }

        private MotorcycleModel? _modeloParaAgregar;
        public MotorcycleModel? ModeloParaAgregar
        {
            get => _modeloParaAgregar;
            set { _modeloParaAgregar = value; OnPropertyChanged(nameof(ModeloParaAgregar)); }
        }

        // ---------------- FORMULARIO PARA CREAR UN MODELO DE MOTO NUEVO ----------------

        private string _nuevaMarca = string.Empty;
        public string NuevaMarca
        {
            get => _nuevaMarca;
            set { _nuevaMarca = value; OnPropertyChanged(nameof(NuevaMarca)); }
        }

        private string _nuevoModelo = string.Empty;
        public string NuevoModelo
        {
            get => _nuevoModelo;
            set { _nuevoModelo = value; OnPropertyChanged(nameof(NuevoModelo)); }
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

        // NUEVO: se usa cuando esta pantalla se abre desde el botón de
        // Compatibilidad del Catálogo, en vez de arrancar vacía como siempre.
        // Solo asigna ProductoSeleccionado - su propio setter ya se encarga
        // de disparar CargarCompatibilidadesActuales() automáticamente,
        // así que no hace falta repetir esa lógica aquí.
        public void SeleccionarProducto(Product producto)
        {
            ProductoSeleccionado = producto;
        }

        private void CargarCompatibilidadesActuales()
        {
            if (ProductoSeleccionado is null)
            {
                CompatibilidadesActuales = new ObservableCollection<ProductCompatibility>();
                return;
            }

            var lista = _productService.ObtenerModelosCompatibles(ProductoSeleccionado.Id);
            CompatibilidadesActuales = new ObservableCollection<ProductCompatibility>(lista);
        }

        public void AgregarCompatibilidad()
        {
            if (ProductoSeleccionado is null)
            {
                MensajeResultado = "Selecciona un producto primero.";
                return;
            }

            if (ModeloParaAgregar is null)
            {
                MensajeResultado = "Selecciona un modelo de moto para agregar.";
                return;
            }

            _motorcycleModelService.AgregarCompatibilidad(ProductoSeleccionado.Id, ModeloParaAgregar.Id);
            CargarCompatibilidadesActuales();
            ModeloParaAgregar = null;
            MensajeResultado = "Compatibilidad agregada correctamente.";
        }

        public void QuitarCompatibilidad(ProductCompatibility item)
        {
            _motorcycleModelService.QuitarCompatibilidad(item.ProductId, item.MotorcycleModelId);
            CargarCompatibilidadesActuales();
        }

        // Crear un modelo de moto nuevo, para cuando el que necesitas todavía no existe
        public void CrearNuevoModelo()
        {
            if (string.IsNullOrWhiteSpace(NuevaMarca) || string.IsNullOrWhiteSpace(NuevoModelo))
            {
                MensajeResultado = "Marca y Modelo son obligatorios para crear uno nuevo.";
                return;
            }

            var nuevo = new MotorcycleModel { Marca = NuevaMarca, Modelo = NuevoModelo };
            _motorcycleModelService.Agregar(nuevo);

            TodosLosModelos = new ObservableCollection<MotorcycleModel>(_motorcycleModelService.ObtenerTodos());
            OnPropertyChanged(nameof(TodosLosModelos));

            NuevaMarca = string.Empty;
            NuevoModelo = string.Empty;
            MensajeResultado = "Modelo de moto creado correctamente.";
        }

        // ---------------- INotifyPropertyChanged ----------------
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string nombrePropiedad)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombrePropiedad));
        }
    }
}