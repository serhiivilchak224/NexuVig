namespace NexuVig.Server.Models;

public class Computador
{
    public int Id { get; set; }
    public string AgentId { get; set; } = "";
    public string Nome { get; set; } = "";
    public string SistemaOperativo { get; set; } = "";
    public string Processador { get; set; } = "";
    public List<string> EnderecosIPv4 { get; set; } = new();
    public string UnidadeDisco { get; set; } = "";
    public DateTime UltimaComunicacao { get; set; }

    // Registo automático: o Server guarda só o hash (SHA-256) do token do computador.
    // Fica a null nos computadores que usam a chave partilhada (NexuVig:ChaveApi).
    public string? TokenHash { get; set; }

    // Um computador registado sozinho só conta depois de aprovado pelo administrador.
    public bool Aprovado { get; set; } = true;

    // Alertas já avisados por email (para não repetir); ver Notificacoes/ServicoNotificacoes.cs.
    public List<string> AlertasNotificados { get; set; } = new();

    public List<Medicao> Medicoes { get; set; } = new();
    public List<Avaria> Avarias { get; set; } = new();
}
