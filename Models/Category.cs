using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventarioRepuestos.Models
{
    // ---------- CATEGORÍAS (árbol: Guardabarros > Delantero/Trasero, etc.) ----------
    public class Category
    {
        public int Id { get; set; }                          // identificador único de la categoría (lo genera la base de datos sola)
        public string Nombre { get; set; } = string.Empty;    // el nombre visible, ej. "Guardabarros", "Delantero"
        public int? ParentId { get; set; }                    // id de la categoría "padre"; si es null, esta es una categoría raíz (nivel más alto)
        public Category? Parent { get; set; }                 // el objeto completo de la categoría padre, para navegar hacia ARRIBA en el árbol

        /*
 * CÓMO FUNCIONA EL ÁRBOL DE CATEGORÍAS (ParentId / Parent)
 * ----------------------------------------------------------
 * ParentId es un número que TÚ asignas a mano al crear la categoría (NO lo genera
 * la base de datos sola, como sí pasa con Id). Es literalmente una copia del Id
 * de otra fila de esta misma tabla, y así es como se arma un árbol en una BD relacional:
 * apuntando de hijo hacia padre con un número.
 *
 * Ejemplo real:
 *
 *   Id | Nombre        | ParentId
 *   ---|---------------|----------
 *   1  | Guardabarros  | null        <- categoría raíz, no tiene padre
 *   2  | Delantero     | 1           <- pertenece a la categoría con Id=1 (Guardabarros)
 *   3  | Trasero       | 1           <- también pertenece a Guardabarros
 *
 * Category? Parent es la versión "cómoda" de lo mismo: en vez de tener que buscar
 * manualmente "¿cuál categoría tiene Id = 1?" cada vez que necesites el padre,
 * EF Core te entrega el objeto completo ya armado.
 *
 *   delantero.ParentId        -> solo el número: 1
 *   delantero.Parent          -> el objeto completo: { Id=1, Nombre="Guardabarros", ParentId=null }
 *   delantero.Parent.Nombre   -> directamente: "Guardabarros"
 *
 * OJO: Parent solo viene lleno si al consultar usas .Include(c => c.Parent).
 * Si no, viene null aunque la categoría sí tenga padre en la base de datos.
 */
        public List<Category> Subcategorias { get; set; } = new(); // lista de categorías "hijas"; para navegar hacia ABAJO en el árbol
        public List<Product> Productos { get; set; } = new(); // todos los productos que están clasificados directamente en esta categoría - una categoría puede tener productos y subcategorías al mismo tiempo

        //se usa la relacion una categoria - muchos productos, para poder obtener todos los productos de una categoria y sus subcategorias
        //y en la capa de service podemos hacer esto: 
        /*
         var categoria = context.Categories
    .Include(c => c.Productos)          // le dice a EF Core: "trae también sus productos"
    .First(c => c.Nombre == "Guardabarros");

var productos = categoria.Productos;    // ya los tienes ahí, sin escribir otra consulta
         */

        //el include se porque tenemos dos clases relacionadas: categoria y producto. 
    }
    /*
Exacto, así es — resumido en una línea: el patrón XId + X? (o List<X>) se usa únicamente cuando existe una relación real con otra clase 
    (sea la misma clase, como Category/Category, u otra distinta, como Product/Category).  
    */
}
