using System;

namespace InventarioRepuestos.DTOs
{
    public class DashboardOperationDto
    {
        public string Producto { get; set; } = "";
        public string Tipo { get; set; } = "";
        public DateTime Fecha { get; set; }          // se llena en UTC
        public decimal Cantidad { get; set; }

        // NUEVO: la fecha en hora local (Colombia), para MOSTRAR en pantalla.
        // En la BD se guarda en UTC; sin convertir, saldría 5 horas adelantada.
        // (Mismo patrón que Sale.FechaLocal, usado en el recibo.)
        public DateTime FechaLocal => Fecha.ToLocalTime();
    }
}