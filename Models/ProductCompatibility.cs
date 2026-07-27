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

        /*
 * CÓMO SE CONECTAN LAS TRES CLASES (Product, MotorcycleModel, ProductCompatibility)
 * ------------------------------------------------------------------------------
 * Product.Compatibilidades y MotorcycleModel.Compatibilidades NO GUARDAN datos propios.
 * Son solo "ventanas" que muestran filas de ProductCompatibility relacionadas con ellas.
 * El dato real (qué producto es compatible con qué moto) vive ÚNICAMENTE aquí,
 * en ProductCompatibility.
 *
 * Por qué ProductCompatibility necesita DOS relaciones (Product Y MotorcycleModel):
 * porque cada fila de esta tabla representa UNA SOLA coincidencia puntual, y una
 * coincidencia siempre tiene dos lados — sin ambos, la fila no dice nada.
 *
 * Ejemplo real, con 3 filas en la tabla ProductCompatibility:
 *
 *   ProductId (10=Carburador) | MotorcycleModelId (1=NKD, 2=SL, 3=Sport)
 *   ---------------------------|------------------------------------------
 *   10                         | 1      <- fila 1: "Carburador es compatible con NKD"
 *   10                         | 2      <- fila 2: "Carburador es compatible con SL"
 *   10                         | 3      <- fila 3: "Carburador es compatible con Sport"
 *
 * Cada una de esas 3 filas necesita SU PROPIO Product (siempre el mismo: Carburador)
 * y SU PROPIO MotorcycleModel (distinto en cada fila: NKD, luego SL, luego Sport).
 * Por eso la clase tiene los dos pares Id+objeto, uno por cada "lado" de la coincidencia.
 *
 * Ahora, cuando pides:
 *   carburador.Compatibilidades
 *      -> EF Core busca: "todas las filas de ProductCompatibility donde ProductId = 10"
 *      -> te devuelve las 3 filas de arriba
 *
 *   nkd125.Compatibilidades
 *      -> EF Core busca: "todas las filas de ProductCompatibility donde MotorcycleModelId = 1"
 *      -> te devuelve solo la fila 1
 *
 * Las listas en Product y MotorcycleModel son atajos de lectura hacia esta tabla.
 * ProductCompatibility es la única que realmente ALMACENA la relación.
 */
    }
    //En resumen: Un carburador conectando 3 motos distintas

    /*
     ProductCompatibility es la única tabla que almacena de verdad la relación. Product.Compatibilidades y 
    MotorcycleModel.Compatibilidades son dos "ventanas" para leer esa tabla desde ángulos distintos — pero también sirven como atajo para 
    escribir/agregar filas nuevas ahí, sin tener que crear el objeto ProductCompatibility a mano tú mismo.
     
     */
}
