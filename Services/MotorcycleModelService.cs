using InventarioRepuestos.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using InventarioRepuestos.Models;

namespace InventarioRepuestos.Services
{
    public class MotorcycleModelService
    {
        private readonly AppDbContext _context;
        public MotorcycleModelService(AppDbContext context)
        {
            _context = context;
        }

        // ---------------- CRUD BÁSICO ----------------

        public MotorcycleModel? ObtenerPorId(int id)
        {
            return _context.MotorcycleModels.Find(id);
        }

        public List<MotorcycleModel> ObtenerTodos()
        {
            return _context.MotorcycleModels.ToList();
        }

        public void Agregar(MotorcycleModel modelo)
        {
            _context.MotorcycleModels.Add(modelo);
            _context.SaveChanges();
        }

        public void Actualizar(MotorcycleModel modelo)
        {
            _context.MotorcycleModels.Update(modelo);
            _context.SaveChanges();
        }

        // OJO: si este modelo ya tiene compatibilidades asociadas, borrarlo podría
        // fallar (o arrastrar esas filas también) según la configuración de borrado
        // en el AppDbContext. Revisar antes de usar en producción.
        public void Eliminar(int id)
        {
            var modelo = _context.MotorcycleModels.Find(id);
            if (modelo != null)
            {
                _context.MotorcycleModels.Remove(modelo);
                _context.SaveChanges();
            }
        }

        // ---------------- MÉTODOS AUXILIARES (compatibilidad, vista "desde la moto") ----------------

        // "¿Este repuesto específico le sirve a esta moto específica?"
        // No necesita Include porque no navega ninguna propiedad de relación,
        // solo pregunta si existe la fila en la tabla puente.
        public bool EsCompatible(int productId, int motorcycleModelId)
        {
            return _context.ProductCompatibilities
                .Any(pc => pc.ProductId == productId && pc.MotorcycleModelId == motorcycleModelId);
        }

        // "¿Qué repuestos le sirven a esta moto?" - vista desde MotorcycleModel.
        // Corregido: se necesita .Include() + .ThenInclude() para que Product
        // venga lleno, si no, cada ProductCompatibility.Product saldría null.
        public List<ProductCompatibility> ObtenerCompatibilidades(int motorcycleModelId)
        {
            return _context.ProductCompatibilities
                .Include(pc => pc.Product)
                .Where(pc => pc.MotorcycleModelId == motorcycleModelId)
                .ToList();
        }

        // Agregar una compatibilidad nueva (que este repuesto sirva para esta moto)
        public void AgregarCompatibilidad(int productId, int motorcycleModelId)
        {
            bool yaExiste = EsCompatible(productId, motorcycleModelId);
            if (yaExiste) return;   // evita duplicados

            _context.ProductCompatibilities.Add(new ProductCompatibility
            {
                ProductId = productId,
                MotorcycleModelId = motorcycleModelId
            });
            _context.SaveChanges();
        }

        // Quitar una compatibilidad existente
        public void QuitarCompatibilidad(int productId, int motorcycleModelId)
        {
            var compatibilidad = _context.ProductCompatibilities
                .FirstOrDefault(pc => pc.ProductId == productId && pc.MotorcycleModelId == motorcycleModelId);

            if (compatibilidad != null)
            {
                _context.ProductCompatibilities.Remove(compatibilidad);
                _context.SaveChanges();
            }
        }
    }
}