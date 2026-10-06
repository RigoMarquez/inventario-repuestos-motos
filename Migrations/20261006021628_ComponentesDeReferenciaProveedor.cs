﻿using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace InventarioRepuestos.Migrations
{
    /// <inheritdoc />
    public partial class ComponentesDeReferenciaProveedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SupplierProductReferences_Products_ProductId",
                table: "SupplierProductReferences");

            migrationBuilder.AlterColumn<int>(
                name: "ProductId",
                table: "SupplierProductReferences",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<decimal>(
                name: "PesoProrrateo",
                table: "PurchaseOrderItems",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "SupplierProductReferenceComponents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SupplierProductReferenceId = table.Column<int>(type: "integer", nullable: false),
                    ProductId = table.Column<int>(type: "integer", nullable: false),
                    UnidadesPorPaquete = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    PorcentajeCosto = table.Column<decimal>(type: "numeric(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierProductReferenceComponents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplierProductReferenceComponents_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupplierProductReferenceComponents_SupplierProductReference~",
                        column: x => x.SupplierProductReferenceId,
                        principalTable: "SupplierProductReferences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierProductReferenceComponents_ProductId",
                table: "SupplierProductReferenceComponents",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierProductReferenceComponents_SupplierProductReference~",
                table: "SupplierProductReferenceComponents",
                columns: new[] { "SupplierProductReferenceId", "ProductId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_SupplierProductReferences_Products_ProductId",
                table: "SupplierProductReferences",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id");

            // RELLENO (Fase 1): cada referencia actual pasa a tener 1 componente
            // (producto único, 1 unidad, 100%), para conservar el comportamiento.
            migrationBuilder.Sql(@"
                INSERT INTO ""SupplierProductReferenceComponents""
                    (""SupplierProductReferenceId"", ""ProductId"", ""UnidadesPorPaquete"", ""PorcentajeCosto"")
                SELECT ""Id"", ""ProductId"", 1, 100
                FROM ""SupplierProductReferences""
                WHERE ""ProductId"" IS NOT NULL;
            ");

            // RELLENO (Fase 1): los ítems históricos conservan el criterio de
            // prorrateo de siempre (peso = cantidad).
            migrationBuilder.Sql(@"
                UPDATE ""PurchaseOrderItems"" SET ""PesoProrrateo"" = ""Cantidad"";
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SupplierProductReferences_Products_ProductId",
                table: "SupplierProductReferences");

            migrationBuilder.DropTable(
                name: "SupplierProductReferenceComponents");

            migrationBuilder.DropColumn(
                name: "PesoProrrateo",
                table: "PurchaseOrderItems");

            migrationBuilder.AlterColumn<int>(
                name: "ProductId",
                table: "SupplierProductReferences",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_SupplierProductReferences_Products_ProductId",
                table: "SupplierProductReferences",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
