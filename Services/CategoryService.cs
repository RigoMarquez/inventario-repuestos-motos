using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using InventarioRepuestos.Data;
using InventarioRepuestos.Models;

namespace InventarioRepuestos.Services
{
    public class CategoryService
    {
        private readonly AppDbContext _context;

        public CategoryService(AppDbContext context)
        {
            _context = context;
        }

        // ---------------- CRUD BÁSICO ----------------

        public void Crear(Category categoria)
        {
            _context.Categories.Add(categoria);
            _context.SaveChanges();
        }

        public Category? ObtenerPorId(int id)
        {
            return _context.Categories.FirstOrDefault(c => c.Id == id);
        }

        public List<Category> ObtenerTodos()
        {
            return _context.Categories.ToList();
        }

        public void Actualizar(Category categoria)
        {
            _context.Categories.Update(categoria);
            _context.SaveChanges();
        }

        // ---------------- MÉTODOS DE NEGOCIO ----------------

        // Las categorías "raíz" (sin padre) - el punto de partida para dibujar el árbol completo
        public List<Category> ObtenerRaices()
        {
            return _context.Categories
                .Where(c => c.ParentId == null)
                .ToList();
        }

        // Una categoría con sus subcategorías directas ya cargadas
        public Category? ObtenerConSubcategorias(int id)
        {
            return _context.Categories
                .Include(c => c.Subcategorias)
                .FirstOrDefault(c => c.Id == id);
        }

        // Antes de borrar una categoría, hay que asegurarse de que no tenga
        // productos ni subcategorías colgando - si no, quedarían "huérfanos".
        public bool PuedeEliminarse(int id)
        {
            var categoria = _context.Categories
                .Include(c => c.Productos)
                .Include(c => c.Subcategorias)
                .FirstOrDefault(c => c.Id == id);

            if (categoria is null) return false;

            return !categoria.Productos.Any() && !categoria.Subcategorias.Any();
        }
    }
}