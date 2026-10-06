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
        public List<Category> Subcategorias { get; set; } = new(); // lista de categorías "hijas"; para navegar hacia ABAJO en el árbol
        public List<Product> Productos { get; set; } = new(); // todos los productos que están clasificados directamente en esta categoría - una categoría puede tener productos y subcategorías al mismo tiempo

    }
}
