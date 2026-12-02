using RumoAoTopo.CareerSim;
using RumoAoTopo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RumoAoTopo.UI
{
    /// <summary>"Minha carreira": resumo, números, títulos (estante de taças) e temporada por temporada.</summary>
    public sealed partial class GameUi
    {
        void BuildCareerStats()
        {
            var g = Game;
            var d = g.Director;
            if (d == null) { g.BackToMenu(); return; }
            var c = d.State;
            var w = c.world;
            var root = Screen0("MinhaCarreira");
            UiKit.Backdrop(root);
            UiKit.Ribbon(root, "MINHA CARREIRA").At(new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(700f, 124f));

            var box = UiKit.Node("Rolagem", root);
            box.Stretch(24f, 180f, 24f, 220f);
            var content = UiKit.ScrollList(box, 26f);
            ((RectTransform)content.parent).Stretch();

            // ---- cabeçalho: quem é você ----
            var head = UiKit.Panel(UiKit.Row(content, 200f));
            ((RectTransform)head.parent).Stretch(6f, 0f, 14f, 10f);
            var ring = UiKit.Image(head, UiKit.Circle, UiKit.Ink, "Geral");
            ring.rectTransform.At(new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(140f, 140f));
            var inner = UiKit.Image(ring.transform, UiKit.Circle, UiKit.Yellow, "Fundo");
            inner.rectTransform.Stretch(UiKit.Line, UiKit.Line, UiKit.Line, UiKit.Line);
            UiKit.Text(inner.transform, c.Overall.ToString(), 62, UiKit.Ink).rectTransform.Stretch(0f, 0f, 0f, 6f);
            var name = UiKit.Text(head, c.playerName.ToUpperInvariant(), 50, Color.white, TextAnchor.MiddleLeft);
            name.rectTransform.Top(30f, 64f, 180f, 120f);
            FitText(name, 24);
            UiKit.Text(head, $"{c.age} anos  ·  {c.position}  ·  {c.profile}", 30, UiKit.Muted, TextAnchor.MiddleLeft).rectTransform.Top(96f, 44f, 180f, 120f);
            var flag = UiKit.Image(head, Flags.Get(c.nationality ?? "br"), Color.white, "Bandeira");
            flag.preserveAspect = true;
            flag.rectTransform.At(new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(96f, 64f));

            // ---- números da carreira ----
            Section(content, "NÚMEROS DA CARREIRA");
            var r1 = UiKit.Row(content, 190f);
            StatCell(r1, 0, 4, "JOGOS", c.matchesPlayed.ToString());
            StatCell(r1, 1, 4, "GOLS", c.goals.ToString());
            StatCell(r1, 2, 4, "ASSIST.", c.assists.ToString());
            StatCell(r1, 3, 4, "NOTA MÉDIA", c.matchesPlayed > 0 ? F1(c.averageRating) : "–");
            var r2 = UiKit.Row(content, 190f);
            StatCell(r2, 0, 4, "GOLS/JOGO", c.matchesPlayed > 0 ? (c.goals / (float)c.matchesPlayed).ToString("0.00").Replace('.', ',') : "–");
            StatCell(r2, 1, 4, "MELHOR NOTA", c.bestRating > 0f ? F1(c.bestRating) : "–");
            StatCell(r2, 2, 4, "TEMPORADAS", (w.seasons?.Count ?? 0).ToString());
            StatCell(r2, 3, 4, "CLUBES", CareerRecords.Clubs(w, w.clubId).Count.ToString());

            // ---- títulos: estante de taças ----
            var titles = CareerRecords.Titles(w);
            Section(content, $"TÍTULOS ({titles.Count})");
            if (titles.Count == 0)
            {
                var row = UiKit.Row(content, 210f);
                UiKit.Mascot(row, "pisca", "Estante vazia por enquanto... bora mudar isso nesta temporada!", 160f, 620f)
                    .At(new Vector2(0f, 0f), new Vector2(10f, 10f), new Vector2(160f, 160f));
            }
            else
            {
                RectTransform row = null;
                for (int i = 0; i < titles.Count; i++)
                {
                    if (i % 3 == 0) row = UiKit.Row(content, 300f);
                    var t = titles[i];
                    var cell = UiKit.Node("Taca", row);
                    cell.Column(i % 3, 3, 22f);
                    var p = UiKit.Panel(cell, t.major ? UiKit.Yellow : UiKit.Cream);
                    ((RectTransform)p.parent).Stretch(0f, 0f, 0f, 10f);
                    UiKit.Icon(p, t.major ? "trophy" : "star", 120f, new Vector2(0.5f, 1f), new Vector2(0f, -12f));
                    UiKit.Text(p, t.year.ToString(), 36, Color.white).rectTransform.Top(136f, 44f);
                    var n = UiKit.Text(p, t.name, 24, Color.white);
                    n.rectTransform.Top(180f, 64f, 10f, 10f);
                    FitText(n, 16);
                    UiKit.Text(p, t.clubShort, 26, UiKit.Muted).rectTransform.Bottom(8f, 36f);
                }
            }

            // ---- temporada a temporada (a atual em andamento no topo) ----
            Section(content, "TEMPORADA A TEMPORADA");
            SeasonRow(content, d.Season.year, d.Club?.shortName, d.Club != null ? d.Club.id : null, d.League?.displayName,
                $"{d.Position}º (em andamento)", c.seasonApps, c.seasonGoals, c.seasonAssists, c.SeasonAverage, false, false, false, true);
            if (w.seasons != null)
                for (int i = w.seasons.Count - 1; i >= 0; i--)
                {
                    var s = w.seasons[i];
                    SeasonRow(content, s.year, s.clubShort, s.clubId, s.leagueName, $"{s.position}º lugar", s.apps, s.goals, s.assists,
                        s.averageRating, s.champion, s.promoted, s.relegated, false);
                }

            UiKit.Button(root, "VOLTAR", Btn.Yellow, Act(g.BackToMenu), 52).GetComponent<RectTransform>().Bottom(50f, 140f, 220f, 220f);
        }

        void Section(RectTransform content, string title)
        {
            var row = UiKit.Row(content, 70f);
            var t = UiKit.Text(row, title, 40, Color.white, TextAnchor.LowerLeft);
            t.rectTransform.Stretch(10f, 0f, 10f, 6f);
        }

        void StatCell(RectTransform row, int i, int n, string label, string value)
        {
            var cell = UiKit.Node("Numero", row);
            cell.Column(i, n, 20f);
            var p = UiKit.Panel(cell);
            ((RectTransform)p.parent).Stretch(0f, 0f, 0f, 10f);
            var l = UiKit.Text(p, label, 24, UiKit.Muted);
            l.rectTransform.Top(16f, 36f, 6f, 6f);
            FitText(l, 14);
            var v = UiKit.Text(p, value, 64, Color.white);
            v.rectTransform.Stretch(6f, 54f, 6f, 14f);
            FitText(v, 28);
        }

        void SeasonRow(RectTransform content, int year, string clubShort, string clubId, string league, string pos,
            int apps, int goals, int assists, float avg, bool champion, bool promoted, bool relegated, bool current)
        {
            var row = UiKit.Row(content, 190f);
            var p = UiKit.Panel(row, current ? UiKit.NavyLight : (Color?)null);
            ((RectTransform)p.parent).Stretch(6f, 0f, 14f, 10f);
            UiKit.Text(p, year.ToString(), 40, Color.white, TextAnchor.MiddleLeft).rectTransform.At(new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(140f, 50f));
            var club = clubId != null ? d0.ClubDef(clubId) : null;
            if (club != null) UiKit.Raw(p, CrestGenerator.Get(club), "Escudo").rectTransform.At(new Vector2(0f, 0f), new Vector2(30f, 20f), new Vector2(84f, 84f));
            var title = UiKit.Text(p, $"{clubShort}  ·  {league}", 34, Color.white, TextAnchor.MiddleLeft);
            title.rectTransform.Top(16f, 50f, 170f, 150f);
            FitText(title, 18);
            UiKit.Text(p, pos, 28, UiKit.Muted, TextAnchor.MiddleLeft).rectTransform.Top(64f, 40f, 170f, 150f);
            UiKit.Text(p, $"{apps} J   ·   {goals} G   ·   {assists} A   ·   nota {(apps > 0 ? F1(avg) : "–")}", 30, Color.white, TextAnchor.MiddleLeft)
                .rectTransform.Top(112f, 46f, 170f, 30f);
            string badge = champion ? "CAMPEÃO" : promoted ? "ACESSO" : relegated ? "QUEDA" : null;
            if (badge != null)
            {
                var b = UiKit.Image(p, UiKit.RoundFlat, champion ? UiKit.Yellow : promoted ? UiKit.Grass : UiKit.Red, "Selo");
                b.rectTransform.At(new Vector2(1f, 1f), new Vector2(-18f, -16f), new Vector2(190f, 56f));
                b.pixelsPerUnitMultiplier = 2f;
                UiKit.Text(b.transform, badge, 28, Color.white).rectTransform.Stretch(0f, 0f, 0f, 2f);
            }
        }

        CareerDirector d0 => Game.Director;
    }
}
