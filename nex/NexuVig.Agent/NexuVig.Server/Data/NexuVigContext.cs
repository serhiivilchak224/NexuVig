using Microsoft.EntityFrameworkCore;
using NexuVig.Server.Models;

namespace NexuVig.Server.Data;

public class NexuVigContext(DbContextOptions<NexuVigContext> opcoes) : DbContext(opcoes)
{
    public DbSet<Computador> Computadores => Set<Computador>();
    public DbSet<Medicao> Medicoes => Set<Medicao>();
    public DbSet<Utilizador> Utilizadores => Set<Utilizador>();
    public DbSet<Avaria> Avarias => Set<Avaria>();
    public DbSet<Intervencao> Intervencoes => Set<Intervencao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Para o histórico: medições de um computador num período.
        modelBuilder.Entity<Medicao>()
            .HasIndex(m => new { m.ComputadorId, m.DataHora });

        modelBuilder.Entity<Utilizador>()
            .HasIndex(u => u.NomeUtilizador)
            .IsUnique();
    }
}
