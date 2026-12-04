using NexuVig.Server.Seguranca;
using NexuVig.Server.Validacao;
using NexuVig.Shared;
using Xunit;

namespace NexuVig.Server.Tests;

// Cada teste parte de uma medição válida (como a que o Agent envia) e estraga um único valor.
public class ValidadorMedicoesTestes
{
    private static DadosEquipamento MedicaoValida() => new()
    {
        AgentId = "9cf7bf88-f6db-4093-bd3c-6681a24c88aa",
        Nome = "ETPR-SINF12-13",
        SistemaOperativo = "Microsoft Windows 10.0.19045",
        Processador = "Intel(R) Celeron(R) CPU G1840 @ 2.80GHz",
        EnderecosIPv4 = ["192.168.0.130", "169.254.115.92"],
        DataHora = DateTimeOffset.UtcNow,
        UtilizacaoCPU = 12.5,
        MemoriaTotalGiB = 3.9,
        MemoriaDisponivelGiB = 0.6,
        UtilizacaoRAM = 85,
        UnidadeDisco = @"C:\",
        DiscoTotalGiB = 223,
        DiscoLivreGiB = 138.3,
        TempoLigadoSegundos = 4500
    };

    [Fact]
    public void MedicaoNormalEAceite() =>
        Assert.Empty(ValidadorMedicoes.Validar(MedicaoValida()));

    [Fact]
    public void ValoresNosLimitesSaoAceites()
    {
        var m = MedicaoValida();
        m.UtilizacaoCPU = 100;
        m.UtilizacaoRAM = 0;
        m.DiscoLivreGiB = m.DiscoTotalGiB;
        m.MemoriaDisponivelGiB = 0;
        m.EnderecosIPv4 = [];
        Assert.Empty(ValidadorMedicoes.Validar(m));
    }

    [Theory]
    [InlineData(150)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void CpuImpossivelERejeitado(double cpu)
    {
        var m = MedicaoValida();
        m.UtilizacaoCPU = cpu;
        Assert.Contains(ValidadorMedicoes.Validar(m), e => e.Contains("UtilizacaoCPU"));
    }

    [Fact]
    public void RamAcimaDe100ERejeitada()
    {
        var m = MedicaoValida();
        m.UtilizacaoRAM = 101;
        Assert.Contains(ValidadorMedicoes.Validar(m), e => e.Contains("UtilizacaoRAM"));
    }

    [Fact]
    public void MemoriaDisponivelMaiorQueTotalERejeitada()
    {
        var m = MedicaoValida();
        m.MemoriaDisponivelGiB = 8;
        Assert.Contains(ValidadorMedicoes.Validar(m), e => e.Contains("MemoriaDisponivelGiB"));
    }

    [Fact]
    public void MemoriaTotalZeroERejeitada()
    {
        var m = MedicaoValida();
        m.MemoriaTotalGiB = 0;
        Assert.Contains(ValidadorMedicoes.Validar(m), e => e.Contains("MemoriaTotalGiB"));
    }

    [Fact]
    public void DiscoLivreMaiorQueTotalERejeitado()
    {
        var m = MedicaoValida();
        m.DiscoLivreGiB = 500;
        Assert.Contains(ValidadorMedicoes.Validar(m), e => e.Contains("DiscoLivreGiB"));
    }

    [Fact]
    public void DiscoNegativoERejeitado()
    {
        var m = MedicaoValida();
        m.DiscoLivreGiB = -5;
        Assert.Contains(ValidadorMedicoes.Validar(m), e => e.Contains("DiscoLivreGiB"));
    }

    [Fact]
    public void TempoLigadoNegativoERejeitado()
    {
        var m = MedicaoValida();
        m.TempoLigadoSegundos = -1;
        Assert.Contains(ValidadorMedicoes.Validar(m), e => e.Contains("TempoLigadoSegundos"));
    }

    [Theory]
    [InlineData("999.1.1.1")]
    [InlineData("ola")]
    [InlineData("::1")]
    [InlineData("10.1")]
    public void EnderecoIPv4InvalidoERejeitado(string ip)
    {
        var m = MedicaoValida();
        m.EnderecosIPv4 = [ip];
        Assert.Contains(ValidadorMedicoes.Validar(m), e => e.Contains("EnderecosIPv4"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("nao-e-um-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void AgentIdInvalidoERejeitado(string agentId)
    {
        var m = MedicaoValida();
        m.AgentId = agentId;
        Assert.Contains(ValidadorMedicoes.Validar(m), e => e.Contains("AgentId"));
    }

    [Fact]
    public void NomeVazioOuMuitoLongoERejeitado()
    {
        var m = MedicaoValida();
        m.Nome = " ";
        Assert.Contains(ValidadorMedicoes.Validar(m), e => e.Contains("Nome"));

        m.Nome = new string('A', 101);
        Assert.Contains(ValidadorMedicoes.Validar(m), e => e.Contains("Nome"));
    }

    [Fact]
    public void VariosErrosSaoTodosIndicados()
    {
        var m = MedicaoValida();
        m.UtilizacaoCPU = 150;
        m.DiscoLivreGiB = 999;
        Assert.Equal(2, ValidadorMedicoes.Validar(m).Count);
    }
}

// Testes das palavras-passe (hash PBKDF2 e recusa das mais comuns).
public class PasswordsTestes
{
    [Fact]
    public void HashVerificaAPalavraPasseCerta()
    {
        string hash = Passwords.CriarHash("k7Pm-x3Qa-9vRt");
        Assert.True(Passwords.Verificar("k7Pm-x3Qa-9vRt", hash));
        Assert.False(Passwords.Verificar("k7Pm-x3Qa-9vRT", hash));
    }

    [Fact]
    public void AMesmaPalavraPasseDaHashesDiferentes() =>
        Assert.NotEqual(Passwords.CriarHash("igual12345"), Passwords.CriarHash("igual12345"));

    [Fact]
    public void HashNaoContemAPalavraPasse() =>
        Assert.DoesNotContain("segredo123", Passwords.CriarHash("segredo123"));

    [Theory]
    [InlineData("12345678")]
    [InlineData("password")]
    [InlineData("Benfica1")]
    public void PalavraPasseComumERecusada(string password) =>
        Assert.NotNull(PasswordsFracas.Motivo(password));

    [Fact]
    public void PalavraPasseGeradaEAceite() =>
        Assert.Null(PasswordsFracas.Motivo("k7Pm-x3Qa-9vRt"));
}
