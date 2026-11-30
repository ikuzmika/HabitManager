using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HabitManager.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMobileReceipts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MobileReceipts",
                columns: table => new
                {
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ClientHabitId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServerHabitId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Operation = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MobileReceipts", x => x.OperationId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MobileReceipts_UserId_ClientHabitId",
                table: "MobileReceipts",
                columns: new[] { "UserId", "ClientHabitId" },
                unique: true,
                filter: "[Operation] = N'Create'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MobileReceipts");
        }
    }
}
