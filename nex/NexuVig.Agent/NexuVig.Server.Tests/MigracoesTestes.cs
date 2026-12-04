using Microsoft.EntityFrameworkCore;
using NexuVig.Server.Data;
using Xunit;

namespace NexuVig.Server.Tests;

// Garante que as migrações estão de acordo com as classes do modelo.
// Se faltar uma migração, o Server não arranca no Render (PendingModelChangesWarning);
// este teste apanha o problema no GitHub, antes de ir para o site.
public class MigracoesTestes
{
    [Fact]
    public void ModeloNaoTemAlteracoesSemMigracao()
    {
        // Não liga à base de dados: só compara o modelo com o snapshot das migrações.
        var opcoes = new DbContextOptionsBuilder<NexuVigContext>()
            .UseNpgsql("Host=localhost;Database=teste")
            .Options;

        using var db = new NexuVigContext(opcoes);
        Assert.False(db.Database.HasPendingModelChanges(),
            "O modelo tem alterações sem migração: criar uma com dotnet ef migrations add.");
    }
}
