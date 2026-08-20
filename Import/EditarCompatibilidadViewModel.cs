using System.Collections.ObjectModel;
using System.ComponentModel;

namespace InventarioRepuestos.Import
{
    // ViewModel simple para el diálogo de "editar compatibilidad" de una línea
    // de la importación. No guarda nada en la base de datos por sí solo - eso
    // pasa después, en ImportPreviewViewModel.ConfirmarImportacion. Aquí solo
    // se agregan/quitan entradas de la lista en memoria.
    public class EditarCompatibilidadViewModel : INotifyPropertyChanged
    {
        // Es la MISMA lista (misma referencia en memoria) que vive en
        // LineaPreview.ModelosCompatiblesPropuestos - por eso no hace falta
        // "guardar" ni "devolver" nada al cerrar el diálogo: cualquier Add/Remove
        // que hagamos aquí ya se refleja automáticamente en la línea original.
        public ObservableCollection<ModeloSugerido> Modelos { get; }

        // Solo para mostrar contexto en el título del diálogo (qué producto es)
        public string DescripcionProducto { get; }

        public EditarCompatibilidadViewModel(ObservableCollection<ModeloSugerido> modelos, string descripcionProducto)
        {
            Modelos = modelos;
            DescripcionProducto = descripcionProducto;
        }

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

        public void AgregarModelo()
        {
            if (string.IsNullOrWhiteSpace(NuevaMarca) || string.IsNullOrWhiteSpace(NuevoModelo))
                return;   // sin mensaje de error - simplemente no hace nada si faltan datos

            Modelos.Add(new ModeloSugerido { Marca = NuevaMarca, Modelo = NuevoModelo });

            NuevaMarca = string.Empty;
            NuevoModelo = string.Empty;
        }

        public void QuitarModelo(ModeloSugerido modelo)
        {
            Modelos.Remove(modelo);
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string nombre) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
    }
}
