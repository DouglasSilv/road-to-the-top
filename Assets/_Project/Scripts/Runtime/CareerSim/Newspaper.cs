using System.Collections.Generic;
using RumoAoTopo.MatchFlow;

namespace RumoAoTopo.CareerSim
{
    /// <summary>O que aconteceu no jogo, visto pelo jornal (preenchido antes e depois de aplicar a partida).</summary>
    public sealed class MatchStory
    {
        public MatchReport report;
        public string player, club, opponent;
        public bool home;
        public int careerGoalsBefore, careerMatchesBefore;
        public int opponentPosition, ourPosition;
        public bool substitute;
    }

    public sealed class NewsArticle
    {
        public string id, kicker, headline, subtitle, body;
        /// <summary>+1 boa notícia, -1 ruim, 0 neutra (muda a cor e o humor do mascote).</summary>
        public int tone;
        public float moraleBonus;
    }

    /// <summary>
    /// Jornal "O Boleiro": escolhe a manchete mais forte do jogo entre os cenários (primeiro que bater, por prioridade).
    /// Para estender, basta acrescentar um cenário na lista <see cref="Scenarios"/>.
    /// </summary>
    public static class Newspaper
    {
        public const string Name = "O BOLEIRO";

        sealed class Scenario
        {
            public string id;
            public System.Func<MatchStory, bool> when;
            public System.Func<MatchStory, NewsArticle> write;
        }

        static int Diff(MatchStory s) => s.report.goalsFor - s.report.goalsAgainst;

        static readonly List<Scenario> Scenarios = new List<Scenario>
        {
            new Scenario
            {
                id = "hat_trick",
                when = s => s.report.heroGoals >= 3,
                write = s => new NewsArticle
                {
                    kicker = "SHOW DE BOLA", tone = 1, moraleBonus = 4f,
                    headline = $"{s.player.ToUpperInvariant()} FAZ HAT-TRICK!",
                    subtitle = $"Três gols e a bola do jogo para casa: {s.club} {s.report.goalsFor} x {s.report.goalsAgainst} {s.opponent}.",
                    body = $"A torcida não sabia mais o que gritar. {s.player} marcou {s.report.heroGoals} vezes e virou assunto em todas as resenhas da cidade."
                }
            },
            new Scenario
            {
                id = "first_goal",
                when = s => s.careerGoalsBefore == 0 && s.report.heroGoals > 0,
                write = s => new NewsArticle
                {
                    kicker = "É DELE!", tone = 1, moraleBonus = 3f,
                    headline = "SAIU O PRIMEIRO!",
                    subtitle = $"{s.player} desencanta e marca o primeiro gol da carreira contra o {s.opponent}.",
                    body = "O garoto correu para a torcida sem saber como comemorar. \"Sonhei com isso a vida inteira\", disse, ainda emocionado."
                }
            },
            new Scenario
            {
                id = "beat_leader",
                when = s => s.opponentPosition == 1 && s.report.Won,
                write = s => new NewsArticle
                {
                    kicker = "ZEBRA?", tone = 1, moraleBonus = 3f,
                    headline = "DERRUBOU O LÍDER!",
                    subtitle = $"{s.club} vence o {s.opponent} por {s.report.goalsFor} x {s.report.goalsAgainst} e embola a tabela.",
                    body = $"Ninguém apostava, mas o time de {s.player} jogou de igual para igual e saiu com os três pontos contra o primeiro colocado."
                }
            },
            new Scenario
            {
                id = "winner",
                when = s => s.report.Won && Diff(s) == 1 && s.report.heroGoals > 0,
                write = s => new NewsArticle
                {
                    kicker = "DECISIVO", tone = 1, moraleBonus = 2f,
                    headline = $"{s.player.ToUpperInvariant()} DECIDE!",
                    subtitle = $"Gol que valeu três pontos: {s.club} {s.report.goalsFor} x {s.report.goalsAgainst} {s.opponent}.",
                    body = "Jogo truncado, nervoso, decidido em um lance. E quem apareceu na hora certa foi ele."
                }
            },
            new Scenario
            {
                id = "gala",
                when = s => s.report.rating >= 8.5f,
                write = s => new NewsArticle
                {
                    kicker = "NOTA ALTA", tone = 1, moraleBonus = 2f,
                    headline = "ATUAÇÃO DE GALA",
                    subtitle = $"Nota {s.report.rating:0.0} para {s.player} no jogo contra o {s.opponent}.",
                    body = "Passes certos, chutes perigosos, disposição de sobra. Os olheiros de clubes maiores já anotaram o nome."
                }
            },
            new Scenario
            {
                id = "playmaker",
                when = s => s.report.heroAssists >= 2,
                write = s => new NewsArticle
                {
                    kicker = "GARÇOM", tone = 1, moraleBonus = 2f,
                    headline = "SERVIÇO DE PRIMEIRA",
                    subtitle = $"{s.player} dá {s.report.heroAssists} assistências e os companheiros agradecem.",
                    body = "Visão de jogo de veterano. \"Se ele passa, a gente só empurra\", brincou o centroavante na saída do vestiário."
                }
            },
            new Scenario
            {
                id = "rout",
                when = s => s.report.Won && Diff(s) >= 4,
                write = s => new NewsArticle
                {
                    kicker = "PASSEIO", tone = 1, moraleBonus = 2f,
                    headline = $"GOLEADA: {s.report.goalsFor} x {s.report.goalsAgainst}!",
                    subtitle = $"{s.club} atropela o {s.opponent} e a torcida sai cantando.",
                    body = "Foi daqueles jogos em que tudo deu certo. O técnico até poupou titulares no fim."
                }
            },
            new Scenario
            {
                id = "debut",
                when = s => s.careerMatchesBefore == 0,
                write = s => new NewsArticle
                {
                    kicker = "ESTREIA", tone = 0, moraleBonus = 1f,
                    headline = "O GAROTO ESTREOU",
                    subtitle = $"{s.player}, 16 anos, faz o primeiro jogo como profissional pelo {s.club}.",
                    body = s.report.rating >= 6.5f
                        ? "Mostrou personalidade e não se escondeu. Promessa para o resto da temporada."
                        : "Sentiu o peso da estreia, mas o técnico pediu paciência: \"É só o começo\"."
                }
            },
            new Scenario
            {
                id = "heavy_loss",
                when = s => s.report.Lost && Diff(s) <= -3,
                write = s => new NewsArticle
                {
                    kicker = "VEXAME", tone = -1, moraleBonus = -3f,
                    headline = "NOITE PARA ESQUECER",
                    subtitle = $"{s.club} leva {s.report.goalsAgainst} do {s.opponent} e a torcida protesta.",
                    body = "Desorganizado do começo ao fim, o time não conseguiu reagir. A semana de treinos promete ser pesada."
                }
            },
            new Scenario
            {
                id = "bad_game",
                when = s => s.report.rating < 5.2f,
                write = s => new NewsArticle
                {
                    kicker = "CRÍTICA", tone = -1, moraleBonus = -2f,
                    headline = "DIA DE POUCA INSPIRAÇÃO",
                    subtitle = $"{s.player} passa em branco e recebe nota {s.report.rating:0.0} contra o {s.opponent}.",
                    body = "Errou passes simples e pouco finalizou. Vai ter que treinar dobrado para recuperar a confiança do técnico."
                }
            },
        };

        /// <summary>Quantos cenários existem (para a tela e os testes).</summary>
        public static int Count => Scenarios.Count;

        /// <summary>A manchete do jogo, ou null se nada chamou a atenção da imprensa.</summary>
        public static NewsArticle Write(MatchStory s)
        {
            if (s?.report == null) return null;
            foreach (var sc in Scenarios)
            {
                if (!sc.when(s)) continue;
                var a = sc.write(s);
                a.id = sc.id;
                return a;
            }
            return null;
        }
    }
}
