using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventarioRepuestos.Migrations
{
    /// <inheritdoc />
    public partial class AgregarUsuarioASale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Usuario",
                table: "Sales",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Usuario",
                table: "Sales");
        }
    }
}
