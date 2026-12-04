using System.Collections.Generic;

namespace NexuVig.Shared
{
    // GET /api/notificacoes: se o email está configurado e para quem vai.
    public class EstadoNotificacoes
    {
        public bool Configurado { get; set; }
        public List<string> Destinatarios { get; set; } = new();
    }
}
