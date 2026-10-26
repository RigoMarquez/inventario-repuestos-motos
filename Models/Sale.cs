using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace InventarioRepuestos.Models
{
    // Mismo patrón que TipoMovimiento/EstadoOrden - un enum para las formas
    // de pago que viste en las 3 facturas reales (efectivo, transferencia, tarjeta).
    public enum FormaPago { Efectivo, Transferencia, Tarjeta }

    // Cómo se ingresó el descuento en la pantalla de venta. En la base de datos
    // solo se guarda el monto final (Sale.Descuento); esto es para la UI.
    public enum TipoDescuento { Pesos, Porcentaje }

    // Ventas registradas DENTRO del sistema: al confirmar una venta, se genera
    // automáticamente el descuento de stock correspondiente (InventoryMovement tipo Salida),
    // en vez de tener que ir aparte a hacer un ajuste manual.
    public class Sale
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; } = DateTime.UtcNow;   // Postgres exige UTC para "timestamp with time zone"
        public string? NumeroFactura { get; set; }
        public decimal Total { get; set; }        // total NETO que paga el cliente (Subtotal - Descuento)
        public decimal Subtotal { get; set; }     // suma de las líneas, antes del descuento
        public decimal Descuento { get; set; }    // monto del descuento en pesos (0 si no hubo)
        public string? Usuario { get; set; }   // quién registró esta venta (antes se buscaba indirectamente en MovimientosGenerados)

        public FormaPago FormaPago { get; set; } = FormaPago.Efectivo;

        public decimal? TotalEntregado { get; set; }   // solo aplica a pago en Efectivo (por eso es nullable); con Transferencia/Tarjeta queda null

        // NUEVO: estado de anulación. La venta NO se borra (trazabilidad): se
        // marca como anulada y se guarda cuándo. El NumeroFactura se conserva.
        public bool EstaAnulada { get; set; }
        public DateTime? FechaAnulacion { get; set; }

        // Propiedad calculada (NO se guarda en la BD): el cambio a devolver.
        // Solo tiene valor real si TotalEntregado fue diligenciado.
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public decimal Cambio => (TotalEntregado ?? Total) - Total;

        // Propiedades calculadas para el recibo. Si hubo descuento, el recibo
        // muestra Subtotal, "Descuento: X%" y TOTAL. El monto NO se imprime
        // (decisión del negocio), pero se guarda en Descuento para auditoría.
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public bool TieneDescuento => Descuento > 0;

        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public decimal PorcentajeDescuento =>
            Subtotal > 0 ? Math.Round(Descuento / Subtotal * 100m, 2, MidpointRounding.AwayFromZero) : 0m;

        // Propiedad calculada: para que ReceiptView sepa si debe mostrar la
        // sección de "Recibido/Cambio" (solo aplica a pagos en Efectivo).
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public bool EsEfectivo => FormaPago == FormaPago.Efectivo;

        // NUEVO: propiedades calculadas para la pantalla "Ventas Registradas".
        // Estado legible ("Activa"/"Anulada") y si se puede anular (las ya
        // anuladas no muestran el botón).
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public string EstadoTexto => EstaAnulada ? "Anulada" : "Activa";

        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public bool PuedeAnular => !EstaAnulada;

        // Propiedad calculada (NO se guarda en la BD): la fecha en hora local
        // (Colombia). En la BD se guarda en UTC (Postgres lo exige para
        // "timestamp with time zone"), pero para MOSTRAR/IMPRIMIR hay que
        // convertirla, si no el recibo saldría 5 horas adelantado.
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public DateTime FechaLocal => Fecha.ToLocalTime();

        // Propiedad calculada (NO se guarda en la BD): suma de las cantidades
        // de todos los items, para el resumen "Total artículos" del recibo.
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public decimal TotalArticulos => Items.Sum(i => i.Cantidad);

        public List<SaleItem> Items { get; set; } = new();

        // Los InventoryMovement (salidas de stock) generados automáticamente a partir de esta venta.
        public List<InventoryMovement> MovimientosGenerados { get; set; } = new();
    }

    // NUEVO: SaleItem ahora implementa INotifyPropertyChanged ("la campanita")
    // para que el DataGrid de "Productos en esta venta" pueda EDITAR la cantidad
    // y avise cuando cambia; así el Total de la venta se recalcula solo.
    public class SaleItem : INotifyPropertyChanged
    {
        public int Id { get; set; }

        public int SaleId { get; set; }
        public Sale? Sale { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        // Antes era una auto-propiedad. Ahora tiene campo de respaldo para poder
        // avisar (PropertyChanged) cuando alguien le cambia la cantidad, por
        // ejemplo editándola directamente en la tabla.
        private decimal _cantidad;
        public decimal Cantidad
        {
            get => _cantidad;
            set
            {
                if (_cantidad == value) return;
                _cantidad = value;
                OnPropertyChanged(nameof(Cantidad));
                OnPropertyChanged(nameof(Subtotal));   // Subtotal se calcula con Cantidad
            }
        }

        public decimal PrecioUnitario { get; set; }

        // Propiedad calculada (mismo patrón que Product.Margen): el total de
        // esta línea específica, para mostrar en el recibo sin tener que hacer
        // la multiplicación en el XAML (WPF no puede multiplicar directo en un
        // Binding sin un Converter - más simple calcularlo aquí una sola vez).
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public decimal Subtotal => Cantidad * PrecioUnitario;

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string nombre) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
    }
}