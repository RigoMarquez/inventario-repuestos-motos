using InventarioRepuestos.Data;
using InventarioRepuestos.Services;
using System.Windows;

namespace InventarioRepuestos.Views
{
    public partial class LowStockView : Window
    {
        public LowStockView()
        {
            InitializeComponent();

            var productService = new ProductService(App.DbContext);

            var productosStockBajo = productService.ProductosConStockBajo();

            ProductosStockBajoGrid.ItemsSource = productosStockBajo;
        }
    }
}