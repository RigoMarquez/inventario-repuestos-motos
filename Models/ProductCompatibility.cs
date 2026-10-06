using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventarioRepuestos.Models
{
    // Tabla intermedia N:M entre Product y MotorcycleModel
    public class ProductCompatibility
    {
        public int ProductId { get; set; }
        public Product? Product { get; set; }

        public int MotorcycleModelId { get; set; }
        public MotorcycleModel? MotorcycleModel { get; set; }

        
    }
}
