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

        /*
 * Esta relación funciona en ambos sentidos: desde Product.Compatibilidades puedes ver
 * para qué modelos de moto sirve un repuesto (ej. el carburador AKT-125 sirve para
 * NKD, Flex, Boxer CT...), y desde MotorcycleModel.Compatibilidades puedes ver, al revés,
 * qué repuestos le sirven a una moto específica (ej. a la NKD 125 le sirven el carburador,
 * la farola, etc.). Es la misma información en la tabla puente ProductCompatibility,
 * solo mirada desde dos ángulos distintos según la pregunta que necesites responder.
 */
    }
}
