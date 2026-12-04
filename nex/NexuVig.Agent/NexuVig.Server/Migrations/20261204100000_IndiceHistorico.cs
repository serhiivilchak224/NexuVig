using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexuVig.Server.Migrations
{
    /// <summary>
    /// Índice (ComputadorId, DataHora) na tabela Medicoes, para o histórico e os gráficos
    /// lerem só as medições do período pedido sem percorrer a tabela toda.
    /// Substitui o índice só de ComputadorId (o novo começa pela mesma coluna e serve para o mesmo).
    /// </summary>
    public partial class IndiceHistorico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Medicoes_ComputadorId",
                table: "Medicoes");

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

            migrationBuilder.CreateIndex(
                name: "IX_Medicoes_ComputadorId",
                table: "Medicoes",
                column: "ComputadorId");
        }
    }
}
