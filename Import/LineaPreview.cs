using System.Collections.ObjectModel;
using System.ComponentModel;
using InventarioRepuestos.Models;

namespace InventarioRepuestos.Import
{
    // Envuelve una LineaImportada (lo que dijo la IA) con el resultado de
    // intentar traducirla a un producto real usando SupplierService.BuscarPorReferencia.
    public class LineaPreview : INotifyPropertyChanged
    {
        private LineaImportada _datos = new();
        public LineaImportada Datos
        {
            get => _datos;
            set
            {
                _datos = value;
                // Cada vez que se asignan los Datos (viene de ImportarAsync),
                // copiamos las sugerencias de la IA a una lista EDITABLE aparte.
                // No usamos Datos.ModelosSugeridos directamente en pantalla,
                // porque el usuario debe poder agregar/quitar sin alterar el
                // dato "crudo" original que vino de Gemini.
                ModelosCompatiblesPropuestos = new ObservableCollection<ModeloSugerido>(_datos.ModelosSugeridos);
            }
        }

        // NUEVO: la lista editable de modelos compatibles para este producto.
        // Empieza con lo que la IA sugirió (puede venir vacía si no detectó
        // nada), y el usuario la puede modificar libremente en el diálogo de
        // "Editar compatibilidad" antes de confirmar la importación.
        private ObservableCollection<ModeloSugerido> _modelosCompatiblesPropuestos = new();
        public ObservableCollection<ModeloSugerido> ModelosCompatiblesPropuestos
        {
            get => _modelosCompatiblesPropuestos;
            set
            {
                _modelosCompatiblesPropuestos = value;
                OnPropertyChanged(nameof(ModelosCompatiblesPropuestos));
                OnPropertyChanged(nameof(TextoCompatibilidad));
            }
        }

        // Texto corto para mostrar en el botón de la tabla, ej. "Compatibilidad (3)"
        public string TextoCompatibilidad => $"Compatibilidad ({ModelosCompatiblesPropuestos.Count})";

        // Si SupplierService.BuscarPorReferencia SÍ encontró el producto,
        // queda aquí automáticamente.
        public Product? ProductoReconocido { get; set; }

        // Si NO se reconoció, el usuario puede elegir manualmente un producto
        // existente desde un ComboBox en la pantalla - esto es lo que se guarda ahí.
        private Product? _productoSeleccionadoManual;
        public Product? ProductoSeleccionadoManual
        {
            get => _productoSeleccionadoManual;
            set
            {
                _productoSeleccionadoManual = value;
                OnPropertyChanged(nameof(ProductoSeleccionadoManual));
                OnPropertyChanged(nameof(Estado));
                OnPropertyChanged(nameof(ProductoFinal));
            }
        }

        // El producto que finalmente se va a usar al confirmar: el reconocido
        // automáticamente, o el elegido a mano si no se reconoció.
        public Product? ProductoFinal => ProductoReconocido ?? ProductoSeleccionadoManual;

        // Texto para mostrar en la columna "Estado" de la tabla
        public string Estado => ProductoFinal is not null ? "✓ Reconocido" : "⚠ Necesita revisión";

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string nombre) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
    }
}