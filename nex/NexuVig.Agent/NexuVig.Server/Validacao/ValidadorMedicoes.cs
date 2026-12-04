using System.Net;
using System.Net.Sockets;
using NexuVig.Shared;

namespace NexuVig.Server.Validacao;

// Regras que uma medição tem de cumprir para ser guardada.
// Protegem a base de dados de valores impossíveis (por erro do Agent ou de alguém a enviar
// dados falsos), que dariam alertas errados e estragariam os gráficos e o histórico.
public static class ValidadorMedicoes
{
    // Limites "fisicamente possíveis" (com folga para computadores grandes).
    public const double MemoriaMaximaGiB = 4096;          // 4 TiB de RAM
    public const double DiscoMaximoGiB = 1_000_000;       // ~1 PiB
    public const long TempoLigadoMaximoSegundos = 10L * 365 * 24 * 3600; // 10 anos
    public const int MaximoEnderecosIPv4 = 32;

    // Devolve a lista de problemas encontrados; vazia quando a medição é válida.
    public static List<string> Validar(DadosEquipamento dados)
    {
        var erros = new List<string>();

        // Identificação
        if (!Guid.TryParse(dados.AgentId, out var id) || id == Guid.Empty)
            erros.Add("AgentId inválido.");
        if (string.IsNullOrWhiteSpace(dados.Nome))
            erros.Add("Nome obrigatório.");
        else if (dados.Nome.Length > 100)
            erros.Add("Nome demasiado longo (máximo 100 caracteres).");
        if (dados.DataHora == default)
            erros.Add("DataHora obrigatória.");

        Texto(erros, dados.SistemaOperativo, 200, "SistemaOperativo");
        Texto(erros, dados.Processador, 200, "Processador");
        Texto(erros, dados.UnidadeDisco, 10, "UnidadeDisco");

        // Percentagens: entre 0 e 100.
        Intervalo(erros, dados.UtilizacaoCPU, 0, 100, "UtilizacaoCPU");
        Intervalo(erros, dados.UtilizacaoRAM, 0, 100, "UtilizacaoRAM");

        // Memória: total positivo e disponível nunca maior do que o total.
        if (Intervalo(erros, dados.MemoriaTotalGiB, 0, MemoriaMaximaGiB, "MemoriaTotalGiB", minimoExclusivo: true) &&
            Intervalo(erros, dados.MemoriaDisponivelGiB, 0, MemoriaMaximaGiB, "MemoriaDisponivelGiB") &&
            dados.MemoriaDisponivelGiB > dados.MemoriaTotalGiB)
        {
            erros.Add("MemoriaDisponivelGiB não pode ser maior do que MemoriaTotalGiB.");
        }

        // Disco: total positivo e livre nunca maior do que o total.
        if (Intervalo(erros, dados.DiscoTotalGiB, 0, DiscoMaximoGiB, "DiscoTotalGiB", minimoExclusivo: true) &&
            Intervalo(erros, dados.DiscoLivreGiB, 0, DiscoMaximoGiB, "DiscoLivreGiB") &&
            dados.DiscoLivreGiB > dados.DiscoTotalGiB)
        {
            erros.Add("DiscoLivreGiB não pode ser maior do que DiscoTotalGiB.");
        }

        if (dados.TempoLigadoSegundos < 0 || dados.TempoLigadoSegundos > TempoLigadoMaximoSegundos)
            erros.Add("TempoLigadoSegundos fora do intervalo permitido.");

        // Endereços IPv4
        var enderecos = dados.EnderecosIPv4 ?? new();
        if (enderecos.Count > MaximoEnderecosIPv4)
            erros.Add($"Demasiados endereços IPv4 (máximo {MaximoEnderecosIPv4}).");
        else if (enderecos.Any(e => !IPAddress.TryParse(e, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork || e.Count(c => c == '.') != 3))
            erros.Add("EnderecosIPv4 contém um endereço inválido.");

        return erros;
    }

    private static void Texto(List<string> erros, string? valor, int maximo, string campo)
    {
        if ((valor ?? "").Length > maximo)
            erros.Add($"{campo} demasiado longo (máximo {maximo} caracteres).");
    }

    // Devolve true quando o valor é válido.
    private static bool Intervalo(List<string> erros, double valor, double minimo, double maximo, string campo, bool minimoExclusivo = false)
    {
        bool valido = double.IsFinite(valor) &&
                      (minimoExclusivo ? valor > minimo : valor >= minimo) &&
                      valor <= maximo;

        if (!valido)
            erros.Add(minimoExclusivo
                ? $"{campo} tem de ser maior do que {minimo} e no máximo {maximo}."
                : $"{campo} tem de estar entre {minimo} e {maximo}.");

        return valido;
    }
}
