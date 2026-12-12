using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modulix.Database.Migrations;

/// <inheritdoc />
public partial class _20261212095246_DockerfileTemplates : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "DockerfileTemplateId",
            table: "modules",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "dockerfile_templates",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                FileName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                StoragePath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_dockerfile_templates", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_modules_DockerfileTemplateId",
            table: "modules",
            column: "DockerfileTemplateId");

        migrationBuilder.CreateIndex(
            name: "IX_dockerfile_templates_StoragePath",
            table: "dockerfile_templates",
            column: "StoragePath",
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_modules_dockerfile_templates_DockerfileTemplateId",
            table: "modules",
            column: "DockerfileTemplateId",
            principalTable: "dockerfile_templates",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_modules_dockerfile_templates_DockerfileTemplateId",
            table: "modules");

        migrationBuilder.DropTable(
            name: "dockerfile_templates");

        migrationBuilder.DropIndex(
            name: "IX_modules_DockerfileTemplateId",
            table: "modules");

        migrationBuilder.DropColumn(
            name: "DockerfileTemplateId",
            table: "modules");
    }
}
