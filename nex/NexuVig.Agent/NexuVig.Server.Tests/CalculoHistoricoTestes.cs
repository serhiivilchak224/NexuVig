using NexuVig.Server.Historico;
using Xunit;
using Leitura = NexuVig.Server.Historico.CalculoHistorico.Leitura;

namespace NexuVig.Server.Tests;

public class CalculoHistoricoTestes
{
    private static readonly DateTime Agora = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

    // Uma medição a cada 30 segundos, como o Agent, a terminar "agora".
    private static List<Leitura> Serie(int quantas, Func<int, (double cpu, double ram, double disco)> valores) =>
        Enumerable.Range(0, quantas)
            .Select(i =>
            {
                var (cpu, ram, disco) = valores(i);
                return new Leitura(Agora.AddSeconds(-30 * (quantas - 1 - i)), cpu, ram, disco);
            })
            .ToList();

    [Fact]
    public void SemMedicoesDaHistoricoVazio()
    {
        var h = CalculoHistorico.Calcular([], 24, Agora);
        Assert.Empty(h.Pontos);
        Assert.Empty(h.Alertas);
        Assert.Equal(0, h.TotalMedicoes);
    }

    [Fact]
    public void SeteDiasNaoPassaDoMaximoDePontos()
    {
        var leituras = Serie(7 * 2880, _ => (10, 50, 60));
        var h = CalculoHistorico.Calcular(leituras, 168, Agora);
        Assert.Equal(7 * 2880, h.TotalMedicoes);
        Assert.InRange(h.Pontos.Count, 1, CalculoHistorico.MaximoPontos + 1);
    }

    [Fact]
    public void PontosSaoAMediaDoIntervalo()
    {
        // 1 hora -> pontos de 30 s: com valores alternados 0/100 em 24 h os pontos de 6 min fazem média 50.
        var leituras = Serie(2880, i => (i % 2 == 0 ? 0 : 100, 40, 70));
        var h = CalculoHistorico.Calcular(leituras, 24, Agora);
        Assert.All(h.Pontos.Skip(1).SkipLast(1), p => Assert.Equal(50, p.CPU));
    }

    [Fact]
    public void PicoCurtoDeCpuNaoContaComoAlerta()
    {
        var leituras = Serie(20, i => (i == 10 ? 100 : 20, 40, 70));
        var h = CalculoHistorico.Calcular(leituras, 1, Agora);
        Assert.DoesNotContain(h.Alertas, a => a.Tipo == "CPU alto");
    }

    [Fact]
    public void CpuAltoSeguidoDaUmPeriodoComOPiorValor()
    {
        var leituras = Serie(20, i => (i is >= 5 and <= 9 ? 95 + (i == 7 ? 4 : 0) : 20, 40, 70));
        var h = CalculoHistorico.Calcular(leituras, 1, Agora);

        var alerta = Assert.Single(h.Alertas);
        Assert.Equal("CPU alto", alerta.Tipo);
        Assert.Equal(5, alerta.Medicoes);
        Assert.Equal(99, alerta.PiorValor);
        Assert.Equal(TimeSpan.FromMinutes(2), alerta.Fim - alerta.Inicio);
    }

    [Fact]
    public void PeriodosPertoUnsDosOutrosContamComoUm()
    {
        // RAM acima de 90 % em 3 blocos separados por 1 minuto abaixo do limite.
        var leituras = Serie(40, i => (20, i is >= 2 and <= 6 or >= 9 and <= 13 or >= 16 and <= 20 ? 92 + (i == 11 ? 5 : 0) : 85, 70));
        var h = CalculoHistorico.Calcular(leituras, 1, Agora);

        var alerta = Assert.Single(h.Alertas);
        Assert.Equal("RAM alta", alerta.Tipo);
        Assert.Equal(15, alerta.Medicoes);
        Assert.Equal(97, alerta.PiorValor);
    }

    [Fact]
    public void DoisPeriodosSeparadosSaoDoisAlertas()
    {
        // Separados por mais de 5 minutos (14 medições = 7 min).
        var leituras = Serie(30, i => (20, i is >= 2 and <= 5 or >= 20 and <= 25 ? 95 : 40, 70));
        var h = CalculoHistorico.Calcular(leituras, 1, Agora);
        Assert.Equal(2, h.Alertas.Count(a => a.Tipo == "RAM alta"));
    }

    [Fact]
    public void DiscoCheioGuardaAMenorPercentagemLivre()
    {
        var leituras = Serie(10, i => (20, 40, 14 - i * 0.5));
        var h = CalculoHistorico.Calcular(leituras, 1, Agora);

        var alerta = Assert.Single(h.Alertas);
        Assert.Equal("Disco cheio", alerta.Tipo);
        Assert.Equal(9.5, alerta.PiorValor, 3);
    }

    [Fact]
    public void PausaLongaTerminaOPeriodoDeAlerta()
    {
        var leituras = new List<Leitura>
        {
            new(Agora.AddMinutes(-30), 95, 40, 70),
            new(Agora.AddMinutes(-29.5), 95, 40, 70),
            // computador desligado 20 minutos
            new(Agora.AddMinutes(-9), 95, 40, 70),
            new(Agora.AddMinutes(-8.5), 95, 40, 70),
        };
        var h = CalculoHistorico.Calcular(leituras, 1, Agora);
        Assert.Equal(2, h.Alertas.Count(a => a.Tipo == "CPU alto"));
    }
}
