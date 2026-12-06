using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;
namespace InventarioRepuestos.ViewModels
{
    public class ProductListViewModel : INotifyPropertyChanged
    {
        private readonly ProductService _productService;
        private readonly CategoryService _categoryService;
        public ProductListViewModel(ProductService productService, CategoryService categoryService)
        {
            _productService = productService;
            _categoryService = categoryService;

            // Agregamos una opción "comodín" al principio de la lista,
            // con Id=-1 (que nunca existe de verdad en la base de datos, mismo
            // truco que ya usamos en CategoryManagementViewModel para "sin padre").
            // Sin esto, una vez elegías una categoría real, no había forma de
            // "soltarla" desde el ComboBox - quedabas atrapado combinándola
            // con cualquier búsqueda de texto para siempre.
            var todasLasCategorias = new Category { Id = -1, Nombre = "(Todas las categorías)" };
            var listaCategorias = new ObservableCollection<Category> { todasLasCategorias };
            foreach (var c in _categoryService.ObtenerTodos())
                listaCategorias.Add(c);
            Categorias = listaCategorias;

            // La dejamos seleccionada por defecto, para que el ComboBox no
            // arranque en blanco - visualmente confirma "sin filtro activo".
            CategoriaSeleccionada = todasLasCategorias;

            // Mismo patrón "comodín" para el filtro de Marca, pero como
            // Marca es solo texto (no una entidad con Id como Category), el
            // comodín es simplemente el string "(Todas las marcas)" - no hace
            // falta ningún Id=-1 aquí, con string.Empty comparado por igualdad
            // de texto es suficiente para distinguirlo de una marca real.
            const string TODAS_LAS_MARCAS = "(Todas las marcas)";
            var listaMarcas = new ObservableCollection<string> { TODAS_LAS_MARCAS };
            foreach (var m in _productService.ObtenerMarcasDisponibles())
                listaMarcas.Add(m);
            Marcas = listaMarcas;
            MarcaSeleccionada = TODAS_LAS_MARCAS;

            // Al abrir la pantalla, mostramos el catálogo completo de una vez
            // (sin esperar a que el usuario escriba algo primero)
            Resultados = new ObservableCollection<Product>(_productService.ObtenerTodos());
        }
        // ---------------- PROPIEDADES CON INotifyPropertyChanged ----------------
        private string _textoBusqueda = string.Empty;
        public string TextoBusqueda
        {
            get => _textoBusqueda;
            set
            {
                _textoBusqueda = value;
                OnPropertyChanged(nameof(TextoBusqueda));
            }
        }
        // Lista de categorías para el ComboBox de filtro - no necesita notificar cambios
        // propia porque se carga una sola vez al abrir y no vuelve a cambiar.
        public ObservableCollection<Category> Categorias { get; }
        // La categoría que el usuario eligió en el ComboBox para filtrar.
        // Si es null, o si es el comodín (Id=-1), significa "todas las
        // categorías" (sin filtrar por esto) - ver la lógica en Buscar().
        private Category? _categoriaSeleccionada;
        public Category? CategoriaSeleccionada
        {
            get => _categoriaSeleccionada;
            set
            {
                _categoriaSeleccionada = value;
                OnPropertyChanged(nameof(CategoriaSeleccionada));
            }
        }

        // Lista de marcas para el ComboBox de filtro - mismo patrón
        // que Categorias, no necesita notificar cambios por sí sola.
        public ObservableCollection<string> Marcas { get; }

        // La marca que el usuario eligió para filtrar. Si es "(Todas las
        // marcas)", significa "sin filtrar por esto" - ver Buscar().
        private string _marcaSeleccionada = string.Empty;
        public string MarcaSeleccionada
        {
            get => _marcaSeleccionada;
            set
            {
                _marcaSeleccionada = value;
                OnPropertyChanged(nameof(MarcaSeleccionada));
            }
        }

        // ObservableCollection en vez de List: esta versión especial de lista
        // YA notifica sus cambios por sí sola para cuando se agregan o
        // quitan elementos (List normal no avisa cambios, ObservableCollection sí).
        // Por eso la usamos para listas que se muestran en pantalla (ej. ListBox).
        private ObservableCollection<Product> _resultados = new();
        public ObservableCollection<Product> Resultados
        {
            get => _resultados;
            set
            {
                _resultados = value;
                OnPropertyChanged(nameof(Resultados));
            }
        }
        // ---------------- MÉTODOS ----------------
        // Se llamaría cuando el usuario le da clic al botón "Buscar", o cuando
        // cambia la categoría o marca seleccionada en el ComboBox (la conexión
        // se hace en el code-behind de la View, como vimos con BotonCumplirAnios_Click).
        //
        // Combina los TRES filtros: si hay texto escrito, filtra por nombre;
        // si además hay una categoría REAL elegida (ni null, ni el comodín
        // Id=-1), filtra también por eso; y si además hay una marca REAL
        // elegida (no el comodín de texto), filtra también por eso encima.
        public void Buscar()
        {
            var encontrados = string.IsNullOrWhiteSpace(TextoBusqueda)
                ? _productService.ObtenerTodos()
                : _productService.BuscarPorNombre(TextoBusqueda);

            if (CategoriaSeleccionada is not null && CategoriaSeleccionada.Id != -1)
                encontrados = encontrados.Where(p => p.CategoryId == CategoriaSeleccionada.Id).ToList();

            if (!string.IsNullOrEmpty(MarcaSeleccionada) && MarcaSeleccionada != "(Todas las marcas)")
                encontrados = encontrados.Where(p => p.Marca == MarcaSeleccionada).ToList();

            Resultados = new ObservableCollection<Product>(encontrados);
        }
        // ---------------- INotifyPropertyChanged - la INotifyPropertyChanged ----------------
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string nombrePropiedad)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombrePropiedad));
        }
    }
}