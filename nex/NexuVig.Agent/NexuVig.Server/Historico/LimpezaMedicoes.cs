using Microsoft.EntityFrameworkCore;
using NexuVig.Server.Data;

namespace NexuVig.Server.Historico;

// Apaga as medições com mais de 30 dias, para a base de dados (plano gratuito do Supabase)
// não crescer sem fim: cada computador envia 2880 medições por dia.
// A última medição de cada computador fica sempre, para o painel continuar a mostrá-lo.
public class LimpezaMedicoes(IServiceScopeFactory fabrica, ILogger<LimpezaMedicoes> logger) : BackgroundService
{
    public static readonly TimeSpan Guardar = TimeSpan.FromDays(30);
    private static readonly TimeSpan Intervalo = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Espera um pouco depois do arranque (as migrações correm primeiro).
        try { await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var ambito = fabrica.CreateScope();
                var db = ambito.ServiceProvider.GetRequiredService<NexuVigContext>();
                var limite = DateTime.UtcNow - Guardar;

                int apagadas = await db.Medicoes
                    .Where(m => m.DataHora < limite &&
                                m.Id != db.Medicoes.Where(x => x.ComputadorId == m.ComputadorId).Max(x => x.Id))
                    .ExecuteDeleteAsync(stoppingToken);

                if (apagadas > 0)
                    logger.LogInformation("Limpeza: {Apagadas} medições com mais de {Dias} dias apagadas.", apagadas, Guardar.Days);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception erro)
            {
                logger.LogWarning(erro, "A limpeza das medições antigas falhou; nova tentativa mais tarde.");
            }

            try { await Task.Delay(Intervalo, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
