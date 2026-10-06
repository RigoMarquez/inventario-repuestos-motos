using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventarioRepuestos.Models
{
    // LA TABLA CLAVE: equivalencia entre TU producto y la referencia que usa cada proveedor.
    // Esto es lo que permite que el sistema sepa que "KAN-4521" (Kanuni) y "AYC-889" (Ayco)
    // son el MISMO producto interno cuando lee el archivo de cada uno.
    public class SupplierProductReference
    {
        public int Id { get; set; }

        // NUEVO (Fase 1): nullable. Un código de proveedor PUEDE ser un "paquete"
        // (ej. una caja que trae 2 piezas distintas) y entonces no apunta a un
        // único producto. Para las referencias normales sigue lleno (es el respaldo).
        public int? ProductId { get; set; }
        public Product? Product { get; set; }

        // NUEVO (Fase 1): las piezas que trae el código del proveedor.
        // Referencia normal = 1 componente (1 unidad, 100%).
        public List<SupplierProductReferenceComponent> Componentes { get; set; } = new();

        public int SupplierId { get; set; }
        public Supplier? Supplier { get; set; }

        public string ReferenciaProveedor { get; set; } = string.Empty;
        public decimal UltimoCosto { get; set; }
        public DateTime? FechaUltimaCompra { get; set; }
    }
    /*
 * SupplierProductReference = tabla de traducción entre "el código que usa el
 * proveedor" y "tu producto interno". Kanuni y Ayco no conocen tu sistema, así
 * que cada uno usa SU PROPIO código para lo que para ti es el mismo tipo de
 * producto (o incluso productos distintos, si son marcas distintas).
 *
 * Cada FILA de esta tabla pertenece a UN SOLO producto y UN SOLO proveedor
 * (por eso ProductId/Product y SupplierId/Supplier son relaciones N:1, no N:M).
 * Lo "muchos" está del lado contrario: un producto puede tener MUCHAS filas
 * aquí (una por cada proveedor que lo vende), y un proveedor puede tener
 * MUCHAS filas aquí (una por cada producto que vende) - eso es lo que reflejan
 * Product.ReferenciasProveedor y Supplier.Referencias, las listas de lectura.
 *
 * Ejemplo con datos reales:
 *
 *   Id | ProductId          | SupplierId  | ReferenciaProveedor | UltimoCosto
 *   ---|--------------------|-------------|-----------------------|-------------
 *   1  | 11 (Farola Kanuni) | 1 (Kanuni)  | "KAN-4521"            | 45.000
 *   2  | 12 (Farola Ayco)   | 2 (Ayco)    | "AYC-889"             | 38.000
 *
 * Cuando el sistema lee el archivo de Kanuni y ve "KAN-4521", busca la fila
 * donde SupplierId=Kanuni Y ReferenciaProveedor="KAN-4521", y ahí encuentra
 * que corresponde al ProductId=11 - así sabe a qué producto sumarle stock.
 *
 * A diferencia de ProductCompatibility, esta clase SÍ tiene Id propio, porque
 * guarda datos adicionales sobre la relación (UltimoCosto, FechaUltimaCompra),
 * no es solo una conexión pura entre dos tablas.
 */
}
/*
 SupplierProductReference necesita las dos relaciones porque cada fila describe un vínculo específico entre un producto tuyo y un 
proveedor concreto — sin ambas piezas, la fila no dice nada completo. Product/ProductId te dice cuál de tus productos es, y 
Supplier/SupplierId te dice de cuál proveedor es esa referencia en particular; juntas responden la pregunta real: "¿qué código usa este 
proveedor específico para este producto específico?" (ej. Kanuni usa "KAN-4521" para tu Farola Boxer, mientras que Ayco usa "AYC-889" 
para esa misma pieza pero en su propia marca). Sin la relación a Product, sabrías de qué proveedor es el código pero no a cuál producto 
tuyo corresponde; sin la relación a Supplier, sabrías qué producto es pero no de cuál proveedor viene ese código específico — por eso 
hacen falta las dos al mismo tiempo.
 */
