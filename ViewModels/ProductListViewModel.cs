using System.Collections.ObjectModel;
using System.ComponentModel;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.ViewModels
{
    public class ProductListViewModel : INotifyPropertyChanged
    {
        private readonly ProductService _productService;

        public ProductListViewModel(ProductService productService)
        {
            _productService = productService;

            // Al abrir la pantalla, mostramos el catálogo completo de una vez
            // (sin esperar a que el usuario escriba algo primero)
            Resultados = new ObservableCollection<Product>(_productService.ObtenerTodos());
        }

        // ---------------- PROPIEDADES CON "CAMPANITA" ----------------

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

        // ObservableCollection en vez de List: esta versión especial de lista
        // YA TIENE su propia "campanita" incorporada para cuando se agregan o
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

        // Se llamaría cuando el usuario le da clic al botón "Buscar"
        // (la conexión botón -> este método se hace en el code-behind de la View,
        // como vimos con BotonCumplirAnios_Click)
        public void Buscar()
        {
            var encontrados = _productService.BuscarPorNombre(TextoBusqueda);
            Resultados = new ObservableCollection<Product>(encontrados);
        }

        // ---------------- INotifyPropertyChanged - la "campanita" ----------------
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string nombrePropiedad)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombrePropiedad));
        }
    }
}