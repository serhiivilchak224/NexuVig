using Microsoft.EntityFrameworkCore;
using NexuVig.Server.Data;

namespace NexuVig.Server.Notificacoes;

// A cada minuto verifica os computadores aprovados e envia um email quando um alerta começa
// (sem comunicação, CPU alto, RAM alta, disco cheio) e quando volta ao normal.
// Os alertas já avisados ficam guardados na base de dados (Computadores.AlertasNotificados),
// para não repetir emails quando o Server reinicia ou acorda.
public class ServicoNotificacoes(
    IServiceScopeFactory fabrica, EnvioEmail email, IConfiguration configuracao, ILogger<ServicoNotificacoes> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!email.Configurado)
        {
            logger.LogInformation("Notificações por email desligadas (falta NexuVig:Email:ChaveBrevo, De ou Para).");
            return;
        }

        try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
        catch (OperationCanceledException) { return; }

        using var temporizador = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                await VerificarAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception erro)
            {
                logger.LogWarning(erro, "A verificação das notificações falhou; nova tentativa daqui a 1 minuto.");
            }
        }
        while (await temporizador.WaitForNextTickAsync(stoppingToken));
    }

    private async Task VerificarAsync(CancellationToken cancelar)
    {
        using var ambito = fabrica.CreateScope();
        var db = ambito.ServiceProvider.GetRequiredService<NexuVigContext>();

        var agora = DateTime.UtcNow;
        var desde = agora - AvaliacaoAlertas.JanelaCpuRam;
        var computadores = await db.Computadores.Where(c => c.Aprovado).ToListAsync(cancelar);

        foreach (var pc in computadores)
        {
            var leituras = await db.Medicoes
                .Where(m => m.ComputadorId == pc.Id && m.DataHora >= desde)
                .OrderBy(m => m.DataHora)
                .Select(m => new AvaliacaoAlertas.Leitura(
                    m.UtilizacaoCPU, m.UtilizacaoRAM,
                    m.DiscoTotalGiB > 0 ? m.DiscoLivreGiB / m.DiscoTotalGiB * 100 : 100))
                .ToListAsync(cancelar);

            var antes = pc.AlertasNotificados.ToHashSet();
            var agoraAtivos = AvaliacaoAlertas.Avaliar(antes, pc.UltimaComunicacao, leituras, agora);

            var novos = agoraAtivos.Except(antes).ToList();
            var resolvidos = antes.Except(agoraAtivos).ToList();
            if (novos.Count == 0 && resolvidos.Count == 0) continue;

            var (enviado, _) = await email.EnviarAsync(Assunto(pc.Nome, novos, resolvidos),
                Texto(pc.Nome, pc.AgentId, novos, resolvidos, leituras, pc.UltimaComunicacao),
                Html(pc.Nome, pc.AgentId, novos, resolvidos, leituras, pc.UltimaComunicacao), cancelar);

            // Só fica registado se o email saiu; se falhou, tenta de novo no minuto seguinte.
            if (enviado)
            {
                pc.AlertasNotificados = agoraAtivos.OrderBy(a => a).ToList();
                await db.SaveChangesAsync(cancelar);
            }
        }
    }

    private static string Assunto(string nome, List<string> novos, List<string> resolvidos) =>
        novos.Count > 0
            ? $"[NexuVig] {nome}: {string.Join(", ", novos)}"
            : $"[NexuVig] {nome}: resolvido ({string.Join(", ", resolvidos)})";

    private string Texto(string nome, string agentId, List<string> novos, List<string> resolvidos,
        List<AvaliacaoAlertas.Leitura> leituras, DateTime ultimaComunicacao)
    {
        var linhas = new List<string> { $"Equipamento: {nome}", "" };

        foreach (var a in novos)
            linhas.Add("ALERTA: " + a + (a == AvaliacaoAlertas.SemComunicacao
                ? $" (última comunicação: {HoraPortugal(ultimaComunicacao):dd/MM/yyyy HH:mm})"
                : ""));
        foreach (var r in resolvidos)
            linhas.Add("Resolvido: " + r);

        if (leituras.Count > 0)
        {
            linhas.Add("");
            linhas.Add($"Últimos 10 minutos: CPU {leituras.Average(l => l.Cpu):F0} % · RAM {leituras.Average(l => l.Ram):F0} % · disco livre {leituras[^1].DiscoLivrePercentagem:F1} %");
        }

        string? painel = configuracao["NexuVig:EnderecoDashboard"];
        if (!string.IsNullOrWhiteSpace(painel))
        {
            linhas.Add("");
            linhas.Add($"Ver no painel: {painel.TrimEnd('/')}/equipamento/{agentId}");
        }

        linhas.Add("");
        linhas.Add("Mensagem automática do NexuVig.");
        return string.Join("\n", linhas);
    }

    private string Html(string nome, string agentId, List<string> novos, List<string> resolvidos,
        List<AvaliacaoAlertas.Leitura> leituras, DateTime ultimaComunicacao)
    {
        var linhas = novos.Select(a => new ModeloEmail.Linha(ModeloEmail.TipoLinha.Alerta, a, Explicacao(a, ultimaComunicacao)))
            .Concat(resolvidos.Select(r => new ModeloEmail.Linha(ModeloEmail.TipoLinha.Resolvido, $"{r}: resolvido", "Voltou ao normal.")))
            .ToList();

        var metricas = leituras.Count == 0 ? null : new List<(string, string)>
        {
            ("CPU", $"{leituras.Average(l => l.Cpu):F0} %"),
            ("RAM", $"{leituras.Average(l => l.Ram):F0} %"),
            ("Disco livre", $"{leituras[^1].DiscoLivrePercentagem:F1} %")
        };

        string? painel = configuracao["NexuVig:EnderecoDashboard"];
        string? link = string.IsNullOrWhiteSpace(painel) ? null : $"{painel.TrimEnd('/')}/equipamento/{agentId}";

        return ModeloEmail.Construir(
            etiqueta: novos.Count > 0 ? "Alerta" : "Resolvido",
            titulo: nome,
            subtitulo: $"{HoraPortugal(DateTime.UtcNow):dd/MM/yyyy HH:mm} · valores médios dos últimos 10 minutos",
            resumo: Assunto(nome, novos, resolvidos),
            linhas: linhas,
            metricas: metricas,
            link: link,
            rodape: "Mensagem automática do NexuVig. Os avisos são enviados quando um alerta começa e quando volta ao normal.");
    }

    private static string Explicacao(string alerta, DateTime ultimaComunicacao) => alerta switch
    {
        AvaliacaoAlertas.SemComunicacao => $"Sem notícias desde {HoraPortugal(ultimaComunicacao):dd/MM HH:mm}. Pode estar desligado ou sem rede.",
        AvaliacaoAlertas.CpuAlto => "Processador acima de 90 % em média nos últimos 10 minutos.",
        AvaliacaoAlertas.RamAlta => "Memória acima de 90 % em média nos últimos 10 minutos.",
        AvaliacaoAlertas.DiscoCheio => "Menos de 15 % de espaço livre no disco.",
        _ => ""
    };

    private static DateTime HoraPortugal(DateTime utc)
    {
        try { return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById("Europe/Lisbon")); }
        catch { return utc; }
    }
}
