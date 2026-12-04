using NexuVig.Shared;

namespace NexuVig.Server.Historico;

// Transforma as medições guardadas no histórico mostrado no Dashboard:
// pontos para o gráfico e períodos em que os limites de alerta foram ultrapassados.
public static class CalculoHistorico
{
    // Os mesmos limites do Dashboard (Monitorizacao.cs).
    public const double LimiteCpuRam = 90;
    public const double LimiteDiscoLivre = 15;

    // No máximo este número de pontos por gráfico (o resto é agrupado por média).
    public const int MaximoPontos = 240;

    // Uma pausa maior do que esta entre medições termina um período de alerta.
    public static readonly TimeSpan PausaMaxima = TimeSpan.FromMinutes(3);

    // Medição simples, independente da base de dados (facilita os testes).
    public readonly record struct Leitura(DateTime DataHora, double Cpu, double Ram, double DiscoLivrePercentagem);

    public static HistoricoEquipamento Calcular(IReadOnlyList<Leitura> leituras, int horas, DateTime agoraUtc)
    {
        var inicio = agoraUtc.AddHours(-horas);
        int segundosPorPonto = Math.Max(30, (int)Math.Ceiling(horas * 3600.0 / MaximoPontos));

        var ordenadas = leituras.OrderBy(l => l.DataHora).ToList();

        var pontos = ordenadas
            .GroupBy(l => (long)((l.DataHora - inicio).TotalSeconds / segundosPorPonto))
            .OrderBy(g => g.Key)
            .Select(g => new PontoHistorico
            {
                DataHora = Utc(inicio.AddSeconds((g.Key + 0.5) * segundosPorPonto)),
                CPU = Math.Round(g.Average(l => l.Cpu), 1),
                RAM = Math.Round(g.Average(l => l.Ram), 1),
                DiscoLivrePercentagem = Math.Round(g.Min(l => l.DiscoLivrePercentagem), 1)
            })
            .ToList();

        var alertas = new List<EpisodioAlerta>();
        // CPU e RAM: só conta a partir de 2 medições seguidas (1 minuto), para ignorar picos curtos.
        alertas.AddRange(Episodios(ordenadas, "CPU alto", l => l.Cpu, l => l.Cpu > LimiteCpuRam, maior: true, minimoMedicoes: 2));
        alertas.AddRange(Episodios(ordenadas, "RAM alta", l => l.Ram, l => l.Ram > LimiteCpuRam, maior: true, minimoMedicoes: 2));
        alertas.AddRange(Episodios(ordenadas, "Disco cheio", l => l.DiscoLivrePercentagem, l => l.DiscoLivrePercentagem < LimiteDiscoLivre, maior: false, minimoMedicoes: 1));

        return new HistoricoEquipamento
        {
            Horas = horas,
            Inicio = Utc(inicio),
            Fim = Utc(agoraUtc),
            SegundosPorPonto = segundosPorPonto,
            TotalMedicoes = ordenadas.Count,
            Pontos = pontos,
            Alertas = alertas.OrderByDescending(a => a.Inicio).ToList()
        };
    }

    private static IEnumerable<EpisodioAlerta> Episodios(
        List<Leitura> leituras, string tipo, Func<Leitura, double> valor,
        Func<Leitura, bool> ultrapassa, bool maior, int minimoMedicoes)
    {
        EpisodioAlerta? atual = null;
        DateTime? anterior = null;

        foreach (var l in leituras)
        {
            bool continua = atual is not null && anterior is DateTime a && l.DataHora - a <= PausaMaxima;

            if (ultrapassa(l))
            {
                if (atual is null || !continua)
                {
                    if (atual is not null && atual.Medicoes >= minimoMedicoes) yield return atual;
                    atual = new EpisodioAlerta { Tipo = tipo, Inicio = Utc(l.DataHora), PiorValor = valor(l) };
                }

                atual.Fim = Utc(l.DataHora);
                atual.Medicoes++;
                atual.PiorValor = maior ? Math.Max(atual.PiorValor, valor(l)) : Math.Min(atual.PiorValor, valor(l));
            }
            else if (atual is not null)
            {
                if (atual.Medicoes >= minimoMedicoes) yield return atual;
                atual = null;
            }

            anterior = l.DataHora;
        }

        if (atual is not null && atual.Medicoes >= minimoMedicoes) yield return atual;
    }

    private static DateTimeOffset Utc(DateTime data) =>
        new(DateTime.SpecifyKind(data, DateTimeKind.Utc));
}
