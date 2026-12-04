using NexuVig.Server.Notificacoes;
using Xunit;
using A = NexuVig.Server.Notificacoes.AvaliacaoAlertas;

namespace NexuVig.Server.Tests;

public class AvaliacaoAlertasTestes
{
    private static readonly DateTime Agora = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

    private static List<A.Leitura> Leituras(double cpu, double ram, double disco, int quantas = 20) =>
        Enumerable.Repeat(new A.Leitura(cpu, ram, disco), quantas).ToList();

    [Fact]
    public void TudoNormalSemAlertas() =>
        Assert.Empty(A.Avaliar([], Agora.AddSeconds(-20), Leituras(30, 60, 50), Agora));

    [Fact]
    public void SemComunicacaoHaMaisDe10Minutos()
    {
        var r = A.Avaliar([], Agora.AddMinutes(-11), [], Agora);
        Assert.Equal([A.SemComunicacao], r);
    }

    [Fact]
    public void DesligadoHaMuitoTempoNaoGeraEmailNovo()
    {
        Assert.Empty(A.Avaliar([], Agora.AddDays(-3), [], Agora));
        // ...mas se já tinha sido avisado, continua em alerta (não manda "resolvido").
        Assert.Equal([A.SemComunicacao], A.Avaliar([A.SemComunicacao], Agora.AddDays(-3), [], Agora));
    }

    [Fact]
    public void VoltarAComunicarResolveOAlerta() =>
        Assert.Empty(A.Avaliar([A.SemComunicacao], Agora.AddSeconds(-20), Leituras(30, 60, 50), Agora));

    [Fact]
    public void CpuAltaEmMediaDaAlerta() =>
        Assert.Contains(A.CpuAlto, A.Avaliar([], Agora.AddSeconds(-20), Leituras(95, 60, 50), Agora));

    [Fact]
    public void PoucasMedicoesNaoChegamParaAlertaDeCpu() =>
        Assert.Empty(A.Avaliar([], Agora.AddSeconds(-20), Leituras(99, 60, 50, quantas: 5), Agora));

    [Fact]
    public void RamEntre85E90MantemOAlertaJaAvisado()
    {
        // Evita emails repetidos quando a RAM anda à volta dos 90 %.
        Assert.Contains(A.RamAlta, A.Avaliar([A.RamAlta], Agora.AddSeconds(-20), Leituras(30, 88, 50), Agora));
        Assert.DoesNotContain(A.RamAlta, A.Avaliar([], Agora.AddSeconds(-20), Leituras(30, 88, 50), Agora));
        Assert.DoesNotContain(A.RamAlta, A.Avaliar([A.RamAlta], Agora.AddSeconds(-20), Leituras(30, 80, 50), Agora));
    }

    [Fact]
    public void DiscoCheioUsaAUltimaMedicao()
    {
        Assert.Contains(A.DiscoCheio, A.Avaliar([], Agora.AddSeconds(-20), Leituras(30, 60, 12, quantas: 1), Agora));
        Assert.Contains(A.DiscoCheio, A.Avaliar([A.DiscoCheio], Agora.AddSeconds(-20), Leituras(30, 60, 16), Agora));
        Assert.Empty(A.Avaliar([A.DiscoCheio], Agora.AddSeconds(-20), Leituras(30, 60, 25), Agora));
    }
}
