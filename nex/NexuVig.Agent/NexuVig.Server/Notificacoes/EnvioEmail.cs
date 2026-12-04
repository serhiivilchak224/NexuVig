using System.Net.Http.Json;

namespace NexuVig.Server.Notificacoes;

// Envia emails pela API HTTPS do Brevo (o plano gratuito do Render bloqueia SMTP).
// Configuração (variáveis de ambiente no Render / User Secrets):
//   NexuVig:Email:ChaveBrevo  chave da API do Brevo
//   NexuVig:Email:De          remetente verificado no Brevo
//   NexuVig:Email:Para        destinatários, separados por vírgulas
public class EnvioEmail(HttpClient http, IConfiguration configuracao, ILogger<EnvioEmail> logger)
{
    private string? Chave => configuracao["NexuVig:Email:ChaveBrevo"];
    private string? De => configuracao["NexuVig:Email:De"];

    public IReadOnlyList<string> Destinatarios =>
        (configuracao["NexuVig:Email:Para"] ?? "")
            .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

    public bool Configurado =>
        !string.IsNullOrWhiteSpace(Chave) && !string.IsNullOrWhiteSpace(De) && Destinatarios.Count > 0;

    public async Task<(bool Enviado, string? Erro)> EnviarAsync(string assunto, string texto, string? html = null, CancellationToken cancelar = default)
    {
        if (!Configurado)
            return (false, "O email não está configurado (NexuVig:Email:ChaveBrevo, De e Para).");

        using var pedido = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email")
        {
            Content = JsonContent.Create(new
            {
                sender = new { name = "NexuVig", email = De },
                to = Destinatarios.Select(e => new { email = e }).ToArray(),
                subject = assunto,
                textContent = texto,
                // Versão bonita (HTML); quem não a puder ver recebe o texto simples.
                htmlContent = html
            }, options: new System.Text.Json.JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull })
        };
        pedido.Headers.Add("api-key", Chave);
        pedido.Headers.Add("accept", "application/json");

        try
        {
            using var resposta = await http.SendAsync(pedido, cancelar);
            if (resposta.IsSuccessStatusCode)
            {
                logger.LogInformation("Email enviado: {Assunto}", assunto);
                return (true, null);
            }

            string detalhe = await resposta.Content.ReadAsStringAsync(cancelar);
            logger.LogWarning("O Brevo recusou o email ({Estado}): {Detalhe}", (int)resposta.StatusCode, detalhe);
            return (false, $"O Brevo recusou o email (HTTP {(int)resposta.StatusCode}).");
        }
        catch (Exception erro) when (erro is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(erro, "Não foi possível contactar o Brevo.");
            return (false, "Não foi possível contactar o serviço de email.");
        }
    }
}
