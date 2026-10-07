using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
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

                // NUEVO (Fase 2): la expansión depende de la cantidad, refrescarla.
                OnPropertyChanged(nameof(TextoExpansion));
                OnPropertyChanged(nameof(NombresExpansion));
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

        // NUEVO (Fase 2): componentes resueltos del código del proveedor.
        // Si trae 1 o más, la línea es un "paquete" (o una referencia normal
        // resuelta por su componente). Vacío = no reconocida por referencia.
        private ObservableCollection<ComponenteResuelto> _componentes = new();
        public ObservableCollection<ComponenteResuelto> Componentes
        {
            get => _componentes;
            set
            {
                _componentes = value;
                OnPropertyChanged(nameof(Componentes));
                OnPropertyChanged(nameof(ComponentesFinales));
                OnPropertyChanged(nameof(Reconocida));
                OnPropertyChanged(nameof(ContieneProductoInactivo));
                OnPropertyChanged(nameof(Estado));
                OnPropertyChanged(nameof(EsPaquete));
                OnPropertyChanged(nameof(MostrarComboManual));
                OnPropertyChanged(nameof(SeExpande));
                OnPropertyChanged(nameof(TextoExpansion));
                OnPropertyChanged(nameof(NombresExpansion));
            }
        }

        // Si la línea NO se reconoció, el usuario puede elegir manualmente un
        // producto existente desde el ComboBox de la pantalla.
        private Product? _productoSeleccionadoManual;
        public Product? ProductoSeleccionadoManual
        {
            get => _productoSeleccionadoManual;
            set
            {
                _productoSeleccionadoManual = value;
                OnPropertyChanged(nameof(ProductoSeleccionadoManual));
                OnPropertyChanged(nameof(ComponentesFinales));
                OnPropertyChanged(nameof(Reconocida));
                OnPropertyChanged(nameof(ContieneProductoInactivo));
                OnPropertyChanged(nameof(Estado));
            }
        }

        // Los componentes que se usarán al confirmar:
        //  - los del paquete (referencia con componentes), o
        //  - 1 sintético si el usuario eligió un producto manual (línea 1:1), o
        //  - vacío si todavía no hay nada.
        public List<ComponenteResuelto> ComponentesFinales
        {
            get
            {
                if (Componentes.Count > 0) return Componentes.ToList();

                if (ProductoSeleccionadoManual is not null)
                    return new List<ComponenteResuelto>
                    {
                        new ComponenteResuelto
                        {
                            Producto = ProductoSeleccionadoManual,
                            UnidadesPorPaquete = 1,
                            PorcentajeCosto = 100
                        }
                    };

                return new List<ComponenteResuelto>();
            }
        }

        // Es "paquete" cuando el código trae componentes definidos.
        public bool EsPaquete => Componentes.Count > 0;

        // El ComboBox manual solo se muestra si la línea NO es un paquete.
        public bool MostrarComboManual => !EsPaquete;

        public bool Reconocida => ComponentesFinales.Count > 0;

        // NUEVO (Fase 3): ¿algún componente final apunta a un producto DESACTIVADO?
        // Un producto inactivo no se ve en el Catálogo; hay que avisar antes de
        // sumarle stock (en silencio). Se refleja en la columna "Estado".
        public bool ContieneProductoInactivo =>
            ComponentesFinales.Any(c => !c.Producto.Activo);

        // Texto para la columna "Estado" de la tabla (3 valores posibles)
        public string Estado =>
            !Reconocida ? "⚠ Necesita revisión"
            : ContieneProductoInactivo ? "⚠ Producto inactivo"
            : "✓ Reconocido";

        // Solo mostramos "Se expande en" cuando el código DE VERDAD se multiplica
        // o se parte:
        //  - más de 1 componente (ej. baberos: IZQ + DER), o
        //  - 1 componente con más de 1 unidad (ej. bujías: caja ×10).
        // Si es 1 a 1, la columna queda vacía (no aporta nada).
        public bool SeExpande => Componentes.Count > 1
                              || (Componentes.Count == 1 && Componentes[0].UnidadesPorPaquete != 1);

        // Texto corto para la columna "Se expande en": ej. "→ 20 × AK-22869".
        public string TextoExpansion
        {
            get
            {
                if (!SeExpande) return string.Empty;
                var partes = Componentes.Select(c =>
                    $"{Datos.Cantidad * c.UnidadesPorPaquete:0.##} × {c.Producto.Sku}");
                return "→ " + string.Join("  +  ", partes);
            }
        }

        // Tooltip con los nombres completos (los SKU solos no siempre bastan).
        public string NombresExpansion
        {
            get
            {
                if (!SeExpande) return string.Empty;
                return string.Join("\n", Componentes.Select(c =>
                    $"{Datos.Cantidad * c.UnidadesPorPaquete:0.##} × {c.Producto.Nombre}"));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string nombre) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
    }
}