using System.Collections.ObjectModel;
using System.ComponentModel;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.ViewModels
{
    public class SupplierManagementViewModel : INotifyPropertyChanged
    {
        private readonly SupplierService _supplierService;

        public SupplierManagementViewModel(SupplierService supplierService)
        {
            _supplierService = supplierService;
            Proveedores = new ObservableCollection<Supplier>(_supplierService.ObtenerTodos());
        }

        // ---------------- LISTA ----------------

        private ObservableCollection<Supplier> _proveedores = new();
        public ObservableCollection<Supplier> Proveedores
        {
            get => _proveedores;
            set { _proveedores = value; OnPropertyChanged(nameof(Proveedores)); }
        }

        // El proveedor seleccionado de la lista, para editarlo. Si es null,
        // el formulario de abajo se usa para CREAR uno nuevo.
        private Supplier? _proveedorSeleccionado;
        public Supplier? ProveedorSeleccionado
        {
            get => _proveedorSeleccionado;
            set
            {
                _proveedorSeleccionado = value;
                OnPropertyChanged(nameof(ProveedorSeleccionado));
                CargarFormularioDesdeSeleccion();
            }
        }

        // ---------------- CAMPOS DEL FORMULARIO ----------------

        private string _nombre = string.Empty;
        public string Nombre
        {
            get => _nombre;
            set { _nombre = value; OnPropertyChanged(nameof(Nombre)); }
        }

        private string _contacto = string.Empty;
        public string Contacto
        {
            get => _contacto;
            set { _contacto = value; OnPropertyChanged(nameof(Contacto)); }
        }

        private string _telefono = string.Empty;
        public string Telefono
        {
            get => _telefono;
            set { _telefono = value; OnPropertyChanged(nameof(Telefono)); }
        }

        private bool _columnaDescuentoEsReal = true;
        public bool ColumnaDescuentoEsReal
        {
            get => _columnaDescuentoEsReal;
            set { _columnaDescuentoEsReal = value; OnPropertyChanged(nameof(ColumnaDescuentoEsReal)); }
        }

        private bool _totalLineaIncluyeIva = true;
        public bool TotalLineaIncluyeIva
        {
            get => _totalLineaIncluyeIva;
            set { _totalLineaIncluyeIva = value; OnPropertyChanged(nameof(TotalLineaIncluyeIva)); }
        }

        private bool _fleteEsLineaDeProducto;
        public bool FleteEsLineaDeProducto
        {
            get => _fleteEsLineaDeProducto;
            set { _fleteEsLineaDeProducto = value; OnPropertyChanged(nameof(FleteEsLineaDeProducto)); }
        }

        private string _mensajeResultado = string.Empty;
        public string MensajeResultado
        {
            get => _mensajeResultado;
            set { _mensajeResultado = value; OnPropertyChanged(nameof(MensajeResultado)); }
        }

        // ---------------- MÉTODOS ----------------

        // Cuando seleccionas un proveedor de la lista, el formulario se llena solo
        // con sus datos actuales - así puedes editarlo directamente.
        private void CargarFormularioDesdeSeleccion()
        {
            if (ProveedorSeleccionado is null)
            {
                LimpiarFormulario();
                return;
            }

            Nombre = ProveedorSeleccionado.Nombre;
            Contacto = ProveedorSeleccionado.Contacto ?? string.Empty;
            Telefono = ProveedorSeleccionado.Telefono ?? string.Empty;
            ColumnaDescuentoEsReal = ProveedorSeleccionado.ColumnaDescuentoEsReal;
            TotalLineaIncluyeIva = ProveedorSeleccionado.TotalLineaIncluyeIva;
            FleteEsLineaDeProducto = ProveedorSeleccionado.FleteEsLineaDeProducto;
        }

        private void LimpiarFormulario()
        {
            Nombre = string.Empty;
            Contacto = string.Empty;
            Telefono = string.Empty;
            ColumnaDescuentoEsReal = true;
            TotalLineaIncluyeIva = true;
            FleteEsLineaDeProducto = false;
        }

        // Un solo método para Guardar: si hay un proveedor seleccionado, actualiza;
        // si no, crea uno nuevo. Así el mismo botón "Guardar" sirve para ambos casos.
        public void Guardar()
        {
            if (string.IsNullOrWhiteSpace(Nombre))
            {
                MensajeResultado = "El nombre es obligatorio.";
                return;
            }

            if (ProveedorSeleccionado is null)
            {
                // Crear uno nuevo
                var nuevo = new Supplier
                {
                    Nombre = Nombre,
                    Contacto = Contacto,
                    Telefono = Telefono,
                    ColumnaDescuentoEsReal = ColumnaDescuentoEsReal,
                    TotalLineaIncluyeIva = TotalLineaIncluyeIva,
                    FleteEsLineaDeProducto = FleteEsLineaDeProducto
                };
                _supplierService.Crear(nuevo);
                MensajeResultado = $"Proveedor '{Nombre}' creado correctamente.";
            }
            else
            {
                // Actualizar el existente
                ProveedorSeleccionado.Nombre = Nombre;
                ProveedorSeleccionado.Contacto = Contacto;
                ProveedorSeleccionado.Telefono = Telefono;
                ProveedorSeleccionado.ColumnaDescuentoEsReal = ColumnaDescuentoEsReal;
                ProveedorSeleccionado.TotalLineaIncluyeIva = TotalLineaIncluyeIva;
                ProveedorSeleccionado.FleteEsLineaDeProducto = FleteEsLineaDeProducto;
                _supplierService.Actualizar(ProveedorSeleccionado);
                MensajeResultado = $"Proveedor '{Nombre}' actualizado correctamente.";
            }

            // Refrescar la lista completa y limpiar el formulario para el siguiente
            Proveedores = new ObservableCollection<Supplier>(_supplierService.ObtenerTodos());
            ProveedorSeleccionado = null;
        }

        public void NuevoProveedor()
        {
            ProveedorSeleccionado = null;   // esto ya dispara LimpiarFormulario() solo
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
