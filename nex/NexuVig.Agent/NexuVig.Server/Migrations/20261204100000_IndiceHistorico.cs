using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexuVig.Server.Migrations
{
    /// <summary>
    /// Índice (ComputadorId, DataHora) na tabela Medicoes, para o histórico e os gráficos
    /// lerem só as medições do período pedido sem percorrer a tabela toda.
    /// </summary>
    public partial class IndiceHistorico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Medicoes_ComputadorId_DataHora",
                table: "Medicoes",
                columns: new[] { "ComputadorId", "DataHora" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Medicoes_ComputadorId_DataHora",
                table: "Medicoes");
        }
    }
}
