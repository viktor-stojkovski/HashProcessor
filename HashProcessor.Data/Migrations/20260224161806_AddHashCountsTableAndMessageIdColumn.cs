using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HashProcessor.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHashCountsTableAndMessageIdColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "MessageId",
                table: "hashes",
                type: "binary(16)",
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateTable(
                name: "hashCounts",
                columns: table => new
                {
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Count = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hashCounts", x => x.Date);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "UX_hashes_messageId",
                table: "hashes",
                column: "MessageId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "hashCounts");

            migrationBuilder.DropIndex(
                name: "UX_hashes_messageId",
                table: "hashes");

            migrationBuilder.DropColumn(
                name: "MessageId",
                table: "hashes");
        }
    }
}
