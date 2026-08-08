using System.ComponentModel;
using InventarioRepuestos.Models;

namespace InventarioRepuestos.Import
{
    // Envuelve una LineaImportada (lo que dijo la IA) con el resultado de
    // intentar traducirla a un producto real usando SupplierService.BuscarPorReferencia.
    public class LineaPreview : INotifyPropertyChanged
    {
        public LineaImportada Datos { get; set; } = new();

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
