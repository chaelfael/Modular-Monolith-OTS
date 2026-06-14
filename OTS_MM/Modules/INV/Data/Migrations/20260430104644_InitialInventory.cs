using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OTS_MM.Modules.INV.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialInventory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "INV");

            migrationBuilder.CreateTable(
                name: "TICKET_CLASS",
                schema: "INV",
                columns: table => new
                {
                    TICKET_CLASS_ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TICKET_CLASS_CODE = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TICKET_CLASS_NAME = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    PRICE = table.Column<decimal>(type: "numeric", nullable: false),
                    CAPACITY = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TICKET_CLASS", x => x.TICKET_CLASS_ID);
                });

            migrationBuilder.CreateTable(
                name: "TICKET",
                schema: "INV",
                columns: table => new
                {
                    TICKET_ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TICKET_NUMBER = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    STATUS = table.Column<string>(type: "text", nullable: false),
                    RESERVED_BY_ORDER_NO = table.Column<string>(type: "text", nullable: false),
                    TICKET_CLASS_ID = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TICKET", x => x.TICKET_ID);
                    table.ForeignKey(
                        name: "FK_TICKET_TICKET_CLASS_TICKET_CLASS_ID",
                        column: x => x.TICKET_CLASS_ID,
                        principalSchema: "INV",
                        principalTable: "TICKET_CLASS",
                        principalColumn: "TICKET_CLASS_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_TICKET_CLASS_ID",
                schema: "INV",
                table: "TICKET",
                column: "TICKET_CLASS_ID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TICKET",
                schema: "INV");

            migrationBuilder.DropTable(
                name: "TICKET_CLASS",
                schema: "INV");
        }
    }
}
