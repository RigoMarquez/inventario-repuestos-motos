using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventarioRepuestos.Models
{
    // ---------- PROVEEDORES ----------
    public class Supplier
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;   // Kanuni, Ayco, Auteco...
        public string? Contacto { get; set; }
        public string? Telefono { get; set; }

        // ---- Configuración de CÓMO este proveedor arma sus facturas/archivos ----
        // No cambia de una compra a otra: es una característica fija de la empresa.
        // El futuro importador automático usa esto para saber cómo leer cada archivo sin adivinar.

        public bool ColumnaDescuentoEsReal { get; set; } = true;
        // true  -> el "DCTO" de sus facturas SÍ reduce el precio (ej. Akita: dcto 5 sí se resta antes del IVA)
        // false -> es informativo o un código interno, no afecta el total (ej. Kanuni/Okla: dcto 13 no resta nada)

        public bool TotalLineaIncluyeIva { get; set; } = true;
        // true  -> el "Total" de cada línea de su factura ya trae el IVA sumado (ej. Ayco, Okla)
        // false -> el IVA se maneja aparte, solo a nivel de todo el pedido (ej. Akita)

        public bool FleteEsLineaDeProducto { get; set; } = false;
        // true  -> el flete aparece como una fila más dentro de la lista de productos, con descripción "FLETE" (ej. DFG)
        //          el importador debe reconocerla y sumarla a PurchaseOrder.Flete, NO crear un producto llamado "FLETE"
        // false -> el flete viene resumido aparte, en el total de la factura (ej. Akita)

        public List<SupplierProductReference> Referencias { get; set; } = new();
        public List<PurchaseOrder> Ordenes { get; set; } = new();

        /*
 * Referencias: todos los códigos de producto que ESTE proveedor te vende.
 * Recuerda SupplierProductReference: es la tabla que traduce "el código que usa
 * el proveedor" <-> "tu producto interno" (ej. Kanuni usa el código KAN-4521 para
 * tu "Farola Boxer"). Un mismo proveedor te vende muchos productos distintos,
 * cada uno con su propio código, así que un Supplier tiene MUCHAS Referencias.
 *
 * Uso real: mostrar todo el catálogo que le compras a un proveedor específico.
 *   kanuni.Referencias -> [ "KAN-4521 -> Farola Boxer", "IMCAP11 -> Capuchón de Bujía", ... ]
 *
 * Ordenes: todos los pedidos de compra que le has hecho a ESTE proveedor a lo
 * largo del tiempo. Cada vez que registras un PurchaseOrder nuevo con este
 * proveedor, queda agregado aquí. Un Supplier puede tener MUCHAS Ordenes.
 *
 * Uso real: ver el historial completo de pedidos a un proveedor, o calcular
 * cuánto le has comprado en total (sumando los Items de cada orden en Ordenes).
 *
 * Mismo patrón 1:N que ya viste en Category.Productos - aquí el "uno" es
 * Supplier, y los "muchos" son sus referencias de productos y sus pedidos.
 */
    }
    /*
 * SupplierProductReference = tabla de traducción entre "el código que usa el
 * proveedor" y "tu producto interno". Kanuni y Ayco no conocen tu sistema, así
 * que cada uno usa SU PROPIO código para lo que para ti es el mismo tipo de
 * producto (o incluso productos distintos, si son marcas distintas).
 *
 * Ejemplo:
 *   "KAN-4521" (código de Kanuni)  ->  Product #11 (Farola Boxer Kanuni)
 *   "AYC-889"  (código de Ayco)    ->  Product #12 (Farola Boxer Ayco)
 *
 * Cuando el sistema lee el archivo de Kanuni y ve "KAN-4521", busca en esta
 * tabla para saber a cuál Product corresponde, y ahí suma el stock.
 */
}
