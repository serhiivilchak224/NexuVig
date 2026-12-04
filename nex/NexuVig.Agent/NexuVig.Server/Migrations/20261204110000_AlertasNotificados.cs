using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexuVig.Server.Migrations
{
    /// <summary>
    /// Coluna AlertasNotificados (text[]) em Computadores: alertas já avisados por email.
    /// </summary>
    public partial class AlertasNotificados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<string>>(
                name: "AlertasNotificados",
                table: "Computadores",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'::text[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AlertasNotificados",
                table: "Computadores");
        }
    }
}
