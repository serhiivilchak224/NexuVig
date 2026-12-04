namespace NexuVig.Server.Notificacoes;

// Decide que alertas de um computador merecem email.
// Mais exigente do que o painel, para não encher a caixa de correio:
// CPU e RAM só contam se a média dos últimos 10 minutos passar dos 90 %.
public static class AvaliacaoAlertas
{
    public const string SemComunicacao = "Sem comunicação";
    public const string CpuAlto = "CPU alto";
    public const string RamAlta = "RAM alta";
    public const string DiscoCheio = "Disco cheio";

    public static readonly TimeSpan TempoSemComunicacao = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan JanelaCpuRam = TimeSpan.FromMinutes(10);
    public const int MinimoMedicoesNaJanela = 10;

    // Para entrar em alerta e para sair (a diferença evita emails repetidos quando o valor
    // anda à volta do limite).
    public const double LimiteCpuRam = 90, SaidaCpuRam = 85;
    public const double LimiteDiscoLivre = 15, SaidaDiscoLivre = 17;

    // Um computador desligado há mais do que isto já não gera email (por exemplo, a máquina
    // virtual de testes desligada há semanas, quando o Server acorda).
    public static readonly TimeSpan IgnorarSemComunicacaoHaMaisDe = TimeSpan.FromHours(24);

    public readonly record struct Leitura(double Cpu, double Ram, double DiscoLivrePercentagem);

    // ativos: alertas já notificados; leituras: medições dos últimos 10 minutos (a última no fim).
    public static HashSet<string> Avaliar(
        IReadOnlyCollection<string> ativos, DateTime ultimaComunicacao, IReadOnlyList<Leitura> leituras, DateTime agoraUtc)
    {
        var resultado = new HashSet<string>();
        var semNoticias = agoraUtc - ultimaComunicacao;

        if (semNoticias > TempoSemComunicacao)
        {
            // Desligado: os outros alertas deixam de fazer sentido.
            if (ativos.Contains(SemComunicacao) || semNoticias <= IgnorarSemComunicacaoHaMaisDe)
                resultado.Add(SemComunicacao);
            return resultado;
        }

        if (leituras.Count >= MinimoMedicoesNaJanela)
        {
            double cpu = leituras.Average(l => l.Cpu);
            double ram = leituras.Average(l => l.Ram);

            if (cpu > LimiteCpuRam || (ativos.Contains(CpuAlto) && cpu > SaidaCpuRam)) resultado.Add(CpuAlto);
            if (ram > LimiteCpuRam || (ativos.Contains(RamAlta) && ram > SaidaCpuRam)) resultado.Add(RamAlta);
        }
        else
        {
            // Poucas medições (acabou de ligar): mantém o que estava.
            if (ativos.Contains(CpuAlto)) resultado.Add(CpuAlto);
            if (ativos.Contains(RamAlta)) resultado.Add(RamAlta);
        }

        if (leituras.Count > 0)
        {
            double disco = leituras[^1].DiscoLivrePercentagem;
            if (disco < LimiteDiscoLivre || (ativos.Contains(DiscoCheio) && disco < SaidaDiscoLivre)) resultado.Add(DiscoCheio);
        }
        else if (ativos.Contains(DiscoCheio))
        {
            resultado.Add(DiscoCheio);
        }

        return resultado;
    }
}
