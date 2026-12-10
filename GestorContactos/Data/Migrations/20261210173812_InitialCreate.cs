using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestorContactos.Data.Migrations;

/// <inheritdoc />
public partial class _20261210173812_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Nombre = table.Column<string>(type: "TEXT", nullable: false),
                Email = table.Column<string>(type: "TEXT", nullable: false),
                PasswordHash = table.Column<string>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Contacts",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Nombres = table.Column<string>(type: "TEXT", nullable: false),
                Apellidos = table.Column<string>(type: "TEXT", nullable: false),
                Dni = table.Column<string>(type: "TEXT", nullable: false),
                Tipo = table.Column<int>(type: "INTEGER", nullable: false),
                FotoFileName = table.Column<string>(type: "TEXT", nullable: true),
                CreatedByUserId = table.Column<int>(type: "INTEGER", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Contacts", x => x.Id);
                table.CheckConstraint("CK_Contacts_Dni_LengthAndDigits", "length(\"Dni\") = 8 AND \"Dni\" NOT GLOB '*[^0-9]*'");
                table.ForeignKey(
                    name: "FK_Contacts_Users_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ContactEmails",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ContactId = table.Column<int>(type: "INTEGER", nullable: false),
                Correo = table.Column<string>(type: "TEXT", nullable: false),
                Etiqueta = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ContactEmails", x => x.Id);
                table.ForeignKey(
                    name: "FK_ContactEmails_Contacts_ContactId",
                    column: x => x.ContactId,
                    principalTable: "Contacts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ContactPhones",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ContactId = table.Column<int>(type: "INTEGER", nullable: false),
                Numero = table.Column<string>(type: "TEXT", nullable: false),
                Etiqueta = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ContactPhones", x => x.Id);
                table.ForeignKey(
                    name: "FK_ContactPhones_Contacts_ContactId",
                    column: x => x.ContactId,
                    principalTable: "Contacts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ContactEmails_ContactId_Correo",
            table: "ContactEmails",
            columns: new[] { "ContactId", "Correo" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ContactPhones_ContactId_Numero",
            table: "ContactPhones",
            columns: new[] { "ContactId", "Numero" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Contacts_CreatedByUserId",
            table: "Contacts",
            column: "CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Contacts_Dni",
            table: "Contacts",
            column: "Dni",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ContactEmails");

        migrationBuilder.DropTable(
            name: "ContactPhones");

        migrationBuilder.DropTable(
            name: "Contacts");

        migrationBuilder.DropTable(
            name: "Users");
    }
}
