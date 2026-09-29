using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.ViewModels
{
    public class VentasRegistradasViewModel : INotifyPropertyChanged
    {
        private readonly SaleService _saleService;

        public VentasRegistradasViewModel(SaleService saleService)
        {
            _saleService = saleService;

            // Por defecto: las ventas de HOY.
            FechaDesde = DateTime.Today;
            FechaHasta = DateTime.Today;

            Buscar();
        }

        // ---------------- FILTRO POR FECHA ----------------

        private DateTime _fechaDesde = DateTime.Today;
        public DateTime FechaDesde
        {
            get => _fechaDesde;
            set { _fechaDesde = value; OnPropertyChanged(nameof(FechaDesde)); }
        }

        private DateTime _fechaHasta = DateTime.Today;
        public DateTime FechaHasta
        {
            get => _fechaHasta;
            set { _fechaHasta = value; OnPropertyChanged(nameof(FechaHasta)); }
        }

        // ---------------- LISTA DE VENTAS ----------------

        private ObservableCollection<Sale> _ventas = new();
        public ObservableCollection<Sale> Ventas
        {
            get => _ventas;
            set { _ventas = value; OnPropertyChanged(nameof(Ventas)); }
        }

        private string _mensajeResultado = string.Empty;
        public string MensajeResultado
        {
            get => _mensajeResultado;
            set { _mensajeResultado = value; OnPropertyChanged(nameof(MensajeResultado)); }
        }

        private bool _esError;
        public bool EsError
        {
            get => _esError;
            set { _esError = value; OnPropertyChanged(nameof(EsError)); }
        }

        // ---------------- MÉTODOS ----------------

        public void Buscar()
        {
            MensajeResultado = string.Empty;
            EsError = false;

            if (FechaDesde > FechaHasta)
            {
                MensajeResultado = "La fecha 'Desde' no puede ser mayor que 'Hasta'.";
                EsError = true;
                Ventas = new ObservableCollection<Sale>();
                return;
            }

            // OJO: en la base de datos la fecha se guarda en UTC, pero el filtro
            // es hora LOCAL. Convertimos el rango local [00:00 .. 23:59:59] a UTC
            // antes de consultar; si no, "hoy" saldría corrido 5 horas.
            DateTime desdeUtc = DateTime.SpecifyKind(FechaDesde.Date, DateTimeKind.Local).ToUniversalTime();
            DateTime hastaUtc = DateTime.SpecifyKind(FechaHasta.Date.AddDays(1).AddTicks(-1), DateTimeKind.Local).ToUniversalTime();

            Ventas = new ObservableCollection<Sale>(_saleService.ObtenerVentasPorRango(desdeUtc, hastaUtc));
        }

        // Anula una venta (no la borra). Devuelve true si salió bien.
        public bool AnularVenta(Sale venta)
        {
            if (venta is null || venta.EstaAnulada) return false;

            try
            {
                _saleService.AnularVenta(venta.Id);

                // Refrescar primero (Buscar limpia el mensaje) y luego informar.
                Buscar();
                MensajeResultado = $"Venta {venta.NumeroFactura} anulada correctamente. El stock fue devuelto.";
                EsError = false;
                return true;
            }
            catch (Exception ex)
            {
                string detalle = ex.InnerException?.Message ?? "(sin detalle adicional)";
                MensajeResultado = $"Error al anular: {ex.Message}\nDetalle: {detalle}";
                EsError = true;
                return false;
            }
        }

        // ---------------- INotifyPropertyChanged ----------------
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string nombre) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
    }
}
