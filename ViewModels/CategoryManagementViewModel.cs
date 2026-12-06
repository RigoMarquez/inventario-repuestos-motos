using System.Collections.ObjectModel;
using System.ComponentModel;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.ViewModels
{
    public class CategoryManagementViewModel : INotifyPropertyChanged
    {
        private readonly CategoryService _categoryService;

        public CategoryManagementViewModel(CategoryService categoryService)
        {
            _categoryService = categoryService;
            Categorias = new ObservableCollection<Category>(_categoryService.ObtenerTodos());
            CargarOpcionesDePadre();
        }

        // ---------------- LISTA ----------------

        private ObservableCollection<Category> _categorias = new();
        public ObservableCollection<Category> Categorias
        {
            get => _categorias;
            set { _categorias = value; OnPropertyChanged(nameof(Categorias)); }
        }

        private Category? _categoriaSeleccionada;
        public Category? CategoriaSeleccionada
        {
            get => _categoriaSeleccionada;
            set
            {
                _categoriaSeleccionada = value;
                OnPropertyChanged(nameof(CategoriaSeleccionada));
                CargarFormularioDesdeSeleccion();
            }
        }

        // Lista para el desplegable "¿cuál es la categoría padre?" - incluye una
        // opción "(Ninguna - categoría raíz)" representada como null en la lista.
        private ObservableCollection<Category?> _opcionesDePadre = new();
        public ObservableCollection<Category?> OpcionesDePadre
        {
            get => _opcionesDePadre;
            set { _opcionesDePadre = value; OnPropertyChanged(nameof(OpcionesDePadre)); }
        }

        // ---------------- CAMPOS DEL FORMULARIO ----------------

        private string _nombre = string.Empty;
        public string Nombre
        {
            get => _nombre;
            set { _nombre = value; OnPropertyChanged(nameof(Nombre)); }
        }

        private Category? _padreSeleccionado;
        public Category? PadreSeleccionado
        {
            get => _padreSeleccionado;
            set { _padreSeleccionado = value; OnPropertyChanged(nameof(PadreSeleccionado)); }
        }

        private string _mensajeResultado = string.Empty;
        public string MensajeResultado
        {
            get => _mensajeResultado;
            set { _mensajeResultado = value; OnPropertyChanged(nameof(MensajeResultado)); }
        }

        // ---------------- MÉTODOS ----------------

        private void CargarOpcionesDePadre()
        {
            // En vez de "null" puro (que se vería en blanco en el ComboBox),
            // usamos una categoría "comodín" con Id=-1 y un texto explicativo.
            // Id=-1 nunca existe de verdad en la base de datos, así que es seguro
            // usarlo como marcador de "sin padre" sin chocar con ningún registro real.
            var sinPadre = new Category { Id = -1, Nombre = "(Ninguna - Categoría raíz)" };

            var lista = new ObservableCollection<Category?> { sinPadre };
            foreach (var c in _categoryService.ObtenerTodos())
                lista.Add(c);
            OpcionesDePadre = lista;
        }

        private void CargarFormularioDesdeSeleccion()
        {
            if (CategoriaSeleccionada is null)
            {
                Nombre = string.Empty;
                PadreSeleccionado = System.Linq.Enumerable.FirstOrDefault(OpcionesDePadre, c => c?.Id == -1);
                return;
            }

            Nombre = CategoriaSeleccionada.Nombre;
            // Buscamos, dentro de las opciones ya cargadas, cuál corresponde al padre actual.
            // Si no tiene padre, seleccionamos el comodín "(Ninguna - Categoría raíz)" (Id=-1).
            PadreSeleccionado = CategoriaSeleccionada.ParentId is null
                ? System.Linq.Enumerable.FirstOrDefault(OpcionesDePadre, c => c?.Id == -1)
                : System.Linq.Enumerable.FirstOrDefault(OpcionesDePadre, c => c?.Id == CategoriaSeleccionada.ParentId);
        }

        public void Guardar()
        {
            if (string.IsNullOrWhiteSpace(Nombre))
            {
                MensajeResultado = "El nombre es obligatorio.";
                return;
            }

            // Evitar que una categoría se ponga a sí misma como su propio padre
            if (CategoriaSeleccionada is not null && PadreSeleccionado?.Id == CategoriaSeleccionada.Id)
            {
                MensajeResultado = "Una categoría no puede ser su propio padre.";
                return;
            }

            // El comodín "(Ninguna - Categoría raíz)" tiene Id=-1; si el usuario lo
            // eligió, el ParentId real que se guarda es null (sin padre).
            int? parentIdReal = (PadreSeleccionado is null || PadreSeleccionado.Id == -1)
                ? null
                : PadreSeleccionado.Id;

            if (CategoriaSeleccionada is null)
            {
                var nueva = new Category
                {
                    Nombre = Nombre,
                    ParentId = parentIdReal
                };
                _categoryService.Crear(nueva);
                MensajeResultado = $"Categoría '{Nombre}' creada correctamente.";
            }
            else
            {
                CategoriaSeleccionada.Nombre = Nombre;
                CategoriaSeleccionada.ParentId = parentIdReal;
                _categoryService.Actualizar(CategoriaSeleccionada);
                MensajeResultado = $"Categoría '{Nombre}' actualizada correctamente.";
            }

            Categorias = new ObservableCollection<Category>(_categoryService.ObtenerTodos());
            CargarOpcionesDePadre();
            CategoriaSeleccionada = null;
        }

        public void NuevaCategoria()
        {
            CategoriaSeleccionada = null;
            MensajeResultado = string.Empty;
        }

        // ---------------- INotifyPropertyChanged ----------------
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string nombrePropiedad)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombrePropiedad));
        }
    }
}
