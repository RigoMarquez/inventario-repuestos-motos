using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventarioRepuestos.Migrations
{
    /// <inheritdoc />
    public partial class AgregarFormaPagoASale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FormaPago",
                table: "Sales",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalEntregado",
                table: "Sales",
                type: "numeric(18,4)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FormaPago",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "TotalEntregado",
                table: "Sales");
        }
    }
}
