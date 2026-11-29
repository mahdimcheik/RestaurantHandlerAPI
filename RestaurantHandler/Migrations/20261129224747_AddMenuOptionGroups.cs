using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantHandler.Migrations
{
    /// <inheritdoc />
    public partial class AddMenuOptionGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MenuOptionGroups",
                columns: table => new
                {
                    MenuId = table.Column<Guid>(type: "uuid", nullable: false),
                    OptionGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    MinChoices = table.Column<int>(type: "integer", nullable: true),
                    MaxChoices = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuOptionGroups", x => new { x.MenuId, x.OptionGroupId });
                    table.CheckConstraint("CK_MenuOptionGroups_Choices", "(\"MinChoices\" IS NULL AND \"MaxChoices\" IS NULL) OR (\"MinChoices\" >= 0 AND \"MaxChoices\" >= 1 AND \"MinChoices\" <= \"MaxChoices\")");
                    table.ForeignKey(
                        name: "FK_MenuOptionGroups_Menus_MenuId",
                        column: x => x.MenuId,
                        principalTable: "Menus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MenuOptionGroups_OptionGroups_OptionGroupId",
                        column: x => x.OptionGroupId,
                        principalTable: "OptionGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MenuOptionGroups_MenuId_Position",
                table: "MenuOptionGroups",
                columns: new[] { "MenuId", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_MenuOptionGroups_OptionGroupId",
                table: "MenuOptionGroups",
                column: "OptionGroupId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MenuOptionGroups");

            migrationBuilder.UpdateData(
                table: "StatusAccount",
                keyColumn: "Id",
                keyValue: new Guid("12e65875-bec4-422a-aad4-c28de0e06fff"),
                column: "Translations",
                value: new Dictionary<string, string> { ["fr"] = "Actif", ["en"] = "Active" });

            migrationBuilder.UpdateData(
                table: "StatusAccount",
                keyColumn: "Id",
                keyValue: new Guid("acc9ddb6-824b-42cb-8276-5d91b6af2003"),
                column: "Translations",
                value: new Dictionary<string, string> { ["fr"] = "En attente", ["en"] = "Pending" });

            migrationBuilder.UpdateData(
                table: "StatusAccount",
                keyColumn: "Id",
                keyValue: new Guid("fd2621ef-85f0-46a6-acdd-c77fb111630f"),
                column: "Translations",
                value: new Dictionary<string, string> { ["fr"] = "Banni", ["en"] = "Banned" });
        }
    }
}
