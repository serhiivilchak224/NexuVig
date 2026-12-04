using System.Net;
using System.Reflection;

namespace NexuVig.Server.Notificacoes;

// Constrói o HTML dos emails a partir do modelo ModeloEmail.html (recurso incorporado).
// Os emails usam tabelas e estilos na própria linha, porque é o que o Gmail e o Outlook mostram bem.
public static class ModeloEmail
{
    public enum TipoLinha { Alerta, Resolvido, Informacao }

    public readonly record struct Linha(TipoLinha Tipo, string Texto, string? Detalhe = null);

    private static readonly Lazy<string> Modelo = new(() =>
    {
        var assembly = Assembly.GetExecutingAssembly();
        string nome = assembly.GetManifestResourceNames().First(n => n.EndsWith("ModeloEmail.html"));
        using var leitor = new StreamReader(assembly.GetManifestResourceStream(nome)!);
        return leitor.ReadToEnd();
    });

    public static string Construir(
        string etiqueta, string titulo, string subtitulo, string resumo,
        IEnumerable<Linha> linhas, IEnumerable<(string Nome, string Valor)>? metricas,
        string? link, string rodape)
    {
        static string E(string? t) => WebUtility.HtmlEncode(t ?? "");

        string htmlLinhas = string.Concat(linhas.Select(l =>
        {
            var (fundo, borda, cor, simbolo) = l.Tipo switch
            {
                TipoLinha.Alerta => ("#fdecec", "#dc2626", "#991b1b", "&#9888;"),
                TipoLinha.Resolvido => ("#e9f7ef", "#16a34a", "#166534", "&#10003;"),
                _ => ("#eef4ff", "#2563eb", "#1e40af", "&#8505;")
            };
            string detalhe = string.IsNullOrWhiteSpace(l.Detalhe)
                ? ""
                : $"<div style=\"font-size:13px;color:#475569;margin-top:2px;\">{E(l.Detalhe)}</div>";
            return $"<div style=\"background:{fundo};border-left:4px solid {borda};border-radius:8px;padding:12px 14px;margin-bottom:8px;\">" +
                   $"<div style=\"font-size:15px;font-weight:600;color:{cor};\">{simbolo}&nbsp; {E(l.Texto)}</div>{detalhe}</div>";
        }));

        var listaMetricas = metricas?.ToList() ?? new();
        string htmlMetricas = listaMetricas.Count == 0 ? "" :
            "<tr><td style=\"padding:8px 24px;\"><table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\"><tr>" +
            string.Concat(listaMetricas.Select(m =>
                $"<td style=\"background:#f6f8fb;border-radius:10px;padding:12px;text-align:center;width:{100 / listaMetricas.Count}%;\">" +
                $"<div style=\"font-size:12px;color:#64748b;\">{E(m.Nome)}</div>" +
                $"<div style=\"font-size:20px;font-weight:700;margin-top:2px;\">{E(m.Valor)}</div></td>"))
                .Replace("</td><td", "</td><td style=\"width:8px;\"></td><td") +
            "</tr></table></td></tr>";

        string htmlBotao = string.IsNullOrWhiteSpace(link) ? "" :
            "<tr><td style=\"padding:16px 24px 8px;\">" +
            $"<a href=\"{E(link)}\" style=\"display:inline-block;background:#2563eb;color:#ffffff;text-decoration:none;font-weight:600;font-size:15px;padding:12px 22px;border-radius:9px;\">Abrir no painel</a>" +
            "</td></tr>";

        return Modelo.Value
            .Replace("{{ETIQUETA}}", E(etiqueta))
            .Replace("{{TITULO}}", E(titulo))
            .Replace("{{SUBTITULO}}", E(subtitulo))
            .Replace("{{RESUMO}}", E(resumo))
            .Replace("{{LINHAS}}", htmlLinhas)
            .Replace("{{METRICAS}}", htmlMetricas)
            .Replace("{{BOTAO}}", htmlBotao)
            .Replace("{{RODAPE}}", E(rodape));
    }
}
