using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventarioRepuestos.Migrations
{
    /// <inheritdoc />
    public partial class AgregarDescuentoASale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Descuento",
                table: "Sales",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Subtotal",
                table: "Sales",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            // RELLENO: las ventas que ya existían no tenían descuento; su
            // Subtotal es el Total que ya estaba guardado. Las ventas nuevas
            // reciben estos valores desde SaleService.
            migrationBuilder.Sql(@"
                UPDATE ""Sales""
                SET ""Subtotal"" = ""Total"",
                    ""Descuento"" = 0;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Descuento",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "Subtotal",
                table: "Sales");
        }
    }
}
