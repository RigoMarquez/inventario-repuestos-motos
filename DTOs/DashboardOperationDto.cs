using System;

namespace InventarioRepuestos.DTOs
{
    public class DashboardOperationDto
    {
        public string Producto { get; set; } = "";
        public string Tipo { get; set; } = "";
        public DateTime Fecha { get; set; }
        public decimal Cantidad { get; set; }
    }
}