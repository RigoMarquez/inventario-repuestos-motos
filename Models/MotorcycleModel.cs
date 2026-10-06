using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventarioRepuestos.Models
{
    // ---------- MODELO DE MOTO (para compatibilidad de repuestos) ----------
    public class MotorcycleModel
    {
        public int Id { get; set; }
        public string Marca { get; set; } = string.Empty;    // AKT, Vivax, Yamaha... (la marca de la MOTO, distinto a Product.Marca que es la marca del REPUESTO)
        public string Modelo { get; set; } = string.Empty;   // Special, NKD...
        public int? AnioDesde { get; set; }                  // año desde el que aplica este modelo (opcional, por si cambió de diseño con los años)
        public int? AnioHasta { get; set; }                  // año hasta el que aplica (opcional, igual que AnioDesde)

        // Propiedad calculada (como StockActualTexto que ya viste): no se guarda
        // en la base de datos, se arma al vuelo combinando Marca y Modelo.
        // [NotMapped] le dice EXPLÍCITAMENTE a EF Core que NO intente crear una
        // columna para esto - sin este atributo, podría generar una migración
        // rara intentando "guardar" algo que en realidad se calcula solo.
        [NotMapped]
        public string NombreCompleto => $"{Marca} {Modelo}";
        public List<ProductCompatibility> Compatibilidades { get; set; } = new(); // un modelo de moto puede ser compatible con muchos repuestos

 
    }
}
