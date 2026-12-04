using System;
using System.Collections.Generic;

namespace NexuVig.Shared
{
    // Histórico de um computador num período (GET /api/historico/{agentId}?horas=24).
    public class HistoricoEquipamento
    {
        public int Horas { get; set; }
        public DateTimeOffset Inicio { get; set; }
        public DateTimeOffset Fim { get; set; }

        // Duração de cada ponto do gráfico (as medições são agrupadas para o gráfico ficar leve).
        public int SegundosPorPonto { get; set; }
        public int TotalMedicoes { get; set; }

        public List<PontoHistorico> Pontos { get; set; } = new();
        public List<EpisodioAlerta> Alertas { get; set; } = new();
    }

    // Média das medições de um intervalo (CPU e RAM) e o menor disco livre nesse intervalo.
    public class PontoHistorico
    {
        public DateTimeOffset DataHora { get; set; }
        public double CPU { get; set; }
        public double RAM { get; set; }
        public double DiscoLivrePercentagem { get; set; }
    }

    // Período em que um limite esteve ultrapassado (medições seguidas acima do limite).
    public class EpisodioAlerta
    {
        // "CPU alto", "RAM alta" ou "Disco cheio"
        public string Tipo { get; set; } = "";
        public DateTimeOffset Inicio { get; set; }
        public DateTimeOffset Fim { get; set; }

        // CPU/RAM: o valor mais alto; disco: a menor percentagem livre.
        public double PiorValor { get; set; }
        public int Medicoes { get; set; }
    }
}
