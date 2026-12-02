using RumoAoTopo.CareerSim;
using RumoAoTopo.Core;
using RumoAoTopo.Data;
using UnityEngine;
using UnityEngine.UI;

namespace RumoAoTopo.UI
{
    /// <summary>Telas do modo carreira: criação, próximo jogo (VS), ficha do jogador, tabela e fim de temporada.</summary>
    public sealed partial class GameUi
    {
        static readonly string[] Positions = { "ATA", "PON", "MEI" };
        static readonly string[] PositionNames = { "ATACANTE", "PONTA", "MEIA" };
        bool _showPlayer;

        // ======================= Criação =======================

        int _createStep;
        string _natContinent, _natSearch;

        static string Fold(string s)
        {
            var d = (s ?? "").Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder();
            foreach (char ch in d)
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToLowerInvariant(ch));
            return sb.ToString();
        }

        /// <summary>Preenche a lista de nacionalidades: do continente escolhido, ou de todos se houver busca.</summary>
        void FillNations(RectTransform content, string continent)
        {
            for (int i = content.childCount - 1; i >= 0; i--) Core.Obj.Kill(content.GetChild(i).gameObject);
            string q = Fold(_natSearch);
            var list = new System.Collections.Generic.List<Nations.Nation>();
            foreach (var n in Nations.All)
                if (q.Length > 0 ? Fold(n.name).Contains(q) : n.continent == continent) list.Add(n);
            list.Sort((a, b) => string.Compare(Fold(a.name), Fold(b.name), System.StringComparison.Ordinal));
            RectTransform row = null;
            for (int i = 0; i < list.Count; i++)
            {
                if (i % 3 == 0) row = UiKit.Row(content, 170f);
                var n = list[i];
                FlagButton(row, i % 3, 3, n.code, n.name, n.code == Game.NewNationality, () => Game.SetNationality(n.code));
            }
            if (list.Count == 0)
                UiKit.Text(UiKit.Row(content, 120f), "Nenhum país encontrado.", 36, UiKit.Muted);
        }

        /// <summary>Botão com bandeira + nome (nacionalidade / país inicial).</summary>
        void FlagButton(RectTransform row, int col, int cols, string code, string name, bool selected, System.Action onClick)
        {
            var face = UiKit.ButtonBase(row, selected ? Btn.Yellow : Btn.Dark, Act(onClick), "Pais", out var b);
            ((RectTransform)b.transform).Span(col / (float)cols, (col + 1) / (float)cols, 8f, 8f);
            var flag = UiKit.Image(face, Flags.Get(code), Color.white, "Bandeira");
            flag.preserveAspect = true;
            flag.rectTransform.At(new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(132f, 88f));
            var t = UiKit.Text(face, name, 30, selected ? UiKit.Ink : Color.white, TextAnchor.LowerCenter, FontStyle.Bold, !selected);
            t.rectTransform.Stretch(6f, 0f, 6f, 12f);
            FitText(t, 16);
        }

        void BuildCareerCreate()
        {
            var g = Game;
            var root = Screen0("NovaCarreira");
            UiKit.Backdrop(root);
            bool step2 = _createStep == 1;
            UiKit.Ribbon(root, step2 ? "ONDE VOCÊ COMEÇA?" : "QUEM É VOCÊ?", Btn.Purple).At(new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(780f, 140f));

            var p = UiKit.Panel(root);
            ((RectTransform)p.parent).Stretch(36f, 210f, 36f, 270f);
            if (!step2)
            {
                Label(p, "Seu nome", 24f);
                UiKit.Input(p, g.NewName ?? "", 24, v => g.NewName = v).rectTransform().Top(74f, 110f, 40f, 40f);
                Label(p, "Sua nacionalidade", 200f);
                // abas de continente (2 linhas de 3)
                var tabs = UiKit.Node("Continentes", p).Top(252f, 196f, 30f, 30f);
                string current = string.IsNullOrEmpty(_natContinent) ? Nations.ContinentOf(g.NewNationality) : _natContinent;
                for (int i = 0; i < Nations.Continents.Length; i++)
                {
                    string cont = Nations.Continents[i];
                    var b = UiKit.Button(tabs, cont == "América do Norte e Central" ? "América do Norte" : cont,
                        cont == current && string.IsNullOrEmpty(_natSearch) ? Btn.Yellow : Btn.Dark,
                        Act(() => { _natContinent = cont; _natSearch = ""; }), 30);
                    var rt = b.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2((i % 3) / 3f, i < 3 ? 0.5f : 0f);
                    rt.anchorMax = new Vector2((i % 3 + 1) / 3f, i < 3 ? 1f : 0.5f);
                    rt.offsetMin = new Vector2(6f, 5f);
                    rt.offsetMax = new Vector2(-6f, -5f);
                }
                // busca por texto (ignora acentos); a lista se atualiza sem remontar a tela (o teclado não fecha)
                var search = UiKit.Input(p, _natSearch ?? "", 30, null);
                search.rectTransform().Top(460f, 100f, 40f, 40f);
                var ph = UiKit.Text(search.transform, "Buscar país...", 40, new Color(0.45f, 0.45f, 0.55f), TextAnchor.MiddleLeft, FontStyle.Bold, false);
                ph.rectTransform.Stretch(34f, 0f, 30f, 0f);
                search.placeholder = ph;
                var lbox = UiKit.Node("Lista", p);
                lbox.Stretch(26f, 576f, 26f, 26f);
                var listContent = UiKit.ScrollList(lbox, 14f);
                ((RectTransform)listContent.parent).Stretch();
                FillNations(listContent, current);
                search.onValueChanged.AddListener(v => { _natSearch = v; FillNations(listContent, current); });
            }
            else
            {
                var nat = UiKit.Node("Nacionalidade", p).Top(26f, 100f, 40f, 40f);
                var fl = UiKit.Image(nat, Flags.Get(g.NewNationality), Color.white, "Bandeira");
                fl.preserveAspect = true;
                fl.rectTransform.At(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(132f, 88f));
                UiKit.Text(nat, $"{g.NewName} · {Nations.NameOf(g.NewNationality)}", 40, Color.white, TextAnchor.MiddleLeft).rectTransform.Stretch(150f, 0f, 0f, 0f);
                UiKit.Text(p, "Em qual país você quer começar? Você joga uma peneira lá e só clubes da divisão mais baixa vão te procurar.",
                    30, UiKit.Muted).rectTransform.Top(140f, 100f, 40f, 40f);
                var box = UiKit.Node("Lista", p);
                box.Stretch(26f, 250f, 26f, 26f);
                var content = UiKit.ScrollList(box, 14f);
                ((RectTransform)content.parent).Stretch();
                RectTransform row = null;
                var ids = WorldRepository.CountryIds();
                int sel = ((g.NewCountry % ids.Length) + ids.Length) % ids.Length;
                for (int i = 0; i < ids.Length; i++)
                {
                    if (i % 3 == 0) row = UiKit.Row(content, 170f);
                    int k = i;
                    var pack = WorldRepository.LoadCountry(ids[i]);
                    FlagButton(row, i % 3, 3, ids[i], pack != null ? pack.country.displayName : ids[i], i == sel, () => g.NewCountry = k);
                }
            }

            var bottom = UiKit.Node("Botoes", root).Bottom(60f, 180f, 36f, 36f);
            UiKit.Button(bottom, "VOLTAR", Btn.Dark, Act(() => { if (step2) _createStep = 0; else g.BackToMenu(); }), 46)
                .GetComponent<RectTransform>().Span(0f, 0.32f, 0f, 14f);
            if (!step2)
                UiKit.Button(bottom, "PRÓXIMO", Btn.Yellow, Act(() => _createStep = 1), 60).GetComponent<RectTransform>().Span(0.32f, 1f, 14f, 0f);
            else
                UiKit.Button(bottom, "IR PARA A PENEIRA", Btn.Yellow, Act(() => { _createStep = 0; g.StartNewCareer(); }), 58)
                    .GetComponent<RectTransform>().Span(0.32f, 1f, 14f, 0f);
            if (g.Career.HasCareer)
                UiKit.Text(root, "Atenção: começar de novo apaga a carreira atual.", 30, UiKit.Red).rectTransform.Bottom(240f, 40f, 30f, 30f);
        }

        // ======================= Peneira =======================

        void BuildTrialIntro()
        {
            var g = Game;
            var root = Screen0("Peneira");
            UiKit.Ribbon(root, "A PENEIRA", Btn.Orange).At(new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(620f, 140f));
            var pack = WorldRepository.LoadCountry(g.NewCountryId);
            string country = pack != null ? pack.country.displayName : g.NewCountryId;

            var p = UiKit.Panel(root);
            ((RectTransform)p.parent).Bottom(250f, 600f, 36f, 36f);
            UiKit.Text(p, "DOMINGO, 8 DA MANHÃ", 34, UiKit.Cyan).rectTransform.Top(26f, 50f);
            var story = UiKit.Text(p,
                $"Campo de terra, arquibancada de madeira. Você veste a camisa do {PrototypeGame.TrialHome} " +
                $"contra o {PrototypeGame.TrialAway}.\n\nOlheiros de clubes pequenos ({country}) estão na arquibancada. " +
                "Quanto melhor a sua nota, mais propostas você recebe.", 36, Color.white, TextAnchor.UpperLeft, FontStyle.Bold, false);
            story.rectTransform.Top(90f, 330f, 40f, 40f);
            story.lineSpacing = 1.15f;
            var chips = UiKit.Node("Info", p).Bottom(30f, 80f, 40f, 40f);
            ((RectTransform)UiKit.Chip(chips, "4", UiKit.Cyan, "4 LANCES").transform.parent).Column(0, 2, 20f);
            ((RectTransform)UiKit.Chip(chips, "!", UiKit.Magenta, "TEM FALTA COM BARREIRA").transform.parent).Column(1, 2, 20f);

            UiKit.Mascot(root, "grita", "Joga simples e chuta com vontade!", 150f, 560f).At(new Vector2(0f, 0f), new Vector2(30f, 870f), new Vector2(150f, 150f));
            UiKit.Button(root, "ENTRAR EM CAMPO", Btn.Yellow, Act(g.StartTrial), 66).GetComponent<RectTransform>().Bottom(60f, 180f, 80f, 80f);
        }

        void BuildTrialOffers()
        {
            var g = Game;
            var root = Screen0("Propostas");
            UiKit.Backdrop(root);
            UiKit.Ribbon(root, "PROPOSTAS", Btn.Orange).At(new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(620f, 140f));

            var ring = UiKit.Image(root, UiKit.Circle, Color.white, "Nota");
            ring.rectTransform.At(new Vector2(0.5f, 1f), new Vector2(-250f, -200f), new Vector2(220f, 220f));
            var inner = UiKit.Image(ring.transform, UiKit.Circle, RatingColor(g.TrialRating), "Cor");
            inner.rectTransform.Stretch(12f, 12f, 12f, 12f);
            UiKit.Title(inner.transform, F1(g.TrialRating), 76, Color.white).rectTransform.Stretch(0f, 0f, 0f, 30f);
            UiKit.Text(inner.transform, "NOTA", 26, Color.white, TextAnchor.LowerCenter).rectTransform.Stretch(0f, 0f, 0f, 22f);
            var who = UiKit.Text(root, $"SEU ESTILO\n<size=62><color=#C7FF47>{g.TrialProfile.ToString().ToUpperInvariant()}</color></size>", 34, Color.white, TextAnchor.MiddleLeft);
            who.rectTransform.At(new Vector2(0.5f, 1f), new Vector2(150f, -230f), new Vector2(520f, 160f));

            var pack = WorldRepository.LoadCountry(g.NewCountryId);
            string league = "";
            if (pack != null)
            {
                var low = pack.country.leagues[0];
                foreach (var l in pack.country.leagues) if (l.tier > low.tier) low = l;
                league = low.displayName;
            }
            UiKit.Text(root, g.TrialOffers.Count == 1 ? $"1 clube da {league} quer você:" : $"{g.TrialOffers.Count} clubes da {league} querem você:",
                36, UiKit.Cyan).rectTransform.Top(450f, 60f, 30f, 30f);

            float y = 530f;
            for (int i = 0; i < g.TrialOffers.Count; i++)
            {
                string id = g.TrialOffers[i];
                var club = pack != null ? WorldRepository.FindClub(pack, id) : null;
                var p = UiKit.Panel(root, i == 0 ? UiKit.NavyLight : (Color?)null);
                ((RectTransform)p.parent).Top(y, 230f, 36f, 36f);
                if (club != null)
                {
                    UiKit.Raw(p, CrestGenerator.Get(club), "Escudo").rectTransform.At(new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(150f, 150f));
                    var nm = UiKit.Text(p, club.name, 44, Color.white, TextAnchor.MiddleLeft);
                    nm.rectTransform.Top(26f, 64f, 190f, 310f);
                    FitText(nm, 22);
                    UiKit.Text(p, $"{club.city}  ·  reputação {club.reputation}", 30, UiKit.Muted, TextAnchor.MiddleLeft, FontStyle.Bold, false)
                        .rectTransform.Top(94f, 44f, 190f, 310f);
                    UiKit.Stars(p, Mathf.Clamp((club.reputation - 20) / 8, 1, 5), 5, 30f).At(new Vector2(0f, 0f), new Vector2(190f, 22f), new Vector2(180f, 40f));
                }
                if (i == 0 && g.TrialOffers.Count > 1)
                {
                    var tag = UiKit.Image(p, UiKit.RoundFlat, UiKit.Magenta, "Melhor");
                    tag.rectTransform.At(new Vector2(1f, 1f), new Vector2(-20f, 18f), new Vector2(270f, 50f));
                    tag.pixelsPerUnitMultiplier = 2f;
                    UiKit.Text(tag.transform, "MELHOR PROPOSTA", 26, Color.white).rectTransform.Stretch();
                }
                string clubId = id;
                UiKit.Button(p, "ASSINAR", Btn.Yellow, Act(() => g.AcceptTrialOffer(clubId)), 44).GetComponent<RectTransform>()
                    .At(new Vector2(1f, 0.5f), new Vector2(-20f, -14f), new Vector2(260f, 120f));
                y += 252f;
            }
            UiKit.Mascot(root, g.TrialOffers.Count > 1 ? "grita" : "feliz",
                g.TrialOffers.Count > 1 ? $"Olha a boa! {g.TrialOffers.Count} clubes querem você. Escolhe com carinho!"
                    : "Uma proposta já é uma boa! Na próxima peneira, nota acima de 6,5 rende mais.", 160f, 640f)
                .At(new Vector2(0f, 0f), new Vector2(30f, 60f), new Vector2(160f, 160f));
        }

        // ======================= Próximo jogo (VS) =======================

        static int StarsFor(float strength) => Mathf.Clamp(Mathf.RoundToInt((strength - 38f) / 9f), 1, 5);

        bool _showKits;

        void BuildCareerHub()
        {
            var g = Game;
            var d = g.Director;
            if (d == null) { g.BackToMenu(); return; }
            var c = d.State;
            var club = d.Club;
            var season = d.Season;
            var status = d.Status;
            var f = d.NextFixture;
            var opp = f != null ? d.ClubDef(d.OpponentOf(f)) : null;
            var root = Screen0("PreJogo");

            // ---- topo: competição, rodada e mando ----
            var head = UiKit.Panel(root);
            ((RectTransform)head.parent).Top(24f, 116f, 30f, 30f);
            int round = Mathf.Min(season.currentRound + 1, season.totalRounds);
            var comp = UiKit.Text(head, d.League?.displayName ?? "", 40, Color.white, TextAnchor.MiddleLeft);
            comp.rectTransform.Top(10f, 52f, 30f, 260f);
            FitText(comp, 22);
            UiKit.Text(head, $"Rodada {round} de {season.totalRounds}", 30, UiKit.Muted, TextAnchor.MiddleLeft).rectTransform.Top(58f, 44f, 30f, 260f);
            if (f != null)
            {
                var tag = UiKit.Image(head, UiKit.RoundFlat, d.IsHome(f) ? UiKit.Grass : UiKit.Orange, "Mando");
                tag.rectTransform.At(new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(230f, 70f));
                tag.pixelsPerUnitMultiplier = 2f;
                UiKit.Text(tag.transform, d.IsHome(f) ? "EM CASA" : "FORA", 34, Color.white).rectTransform.Stretch(0f, 0f, 0f, 3f);
            }

            // ---- placas dos times, na altura dos pés de cada jogador (estilo FIFA) ----
            TeamPlate(root, club, d.StrengthOf(c.world.clubId), d.Position, 0, g.OurAltKit);
            if (f != null && opp != null)
            {
                TeamPlate(root, opp, d.StrengthOf(opp.id), LeagueTable.PositionOf(d.Table(), opp.id), 1, g.OppAltKit);
                var vs = UiKit.Title(root, "VS", 92, Color.white);
                vs.rectTransform.At(new Vector2(0.5f, 0f), new Vector2(0f, 600f), new Vector2(200f, 130f));
            }
            else
            {
                var t = UiKit.Title(root, d.SeasonFinished ? "FIM DA\nTEMPORADA" : "RODADA\nDE FOLGA", 60, Color.white);
                t.rectTransform.At(new Vector2(0.75f, 0f), new Vector2(0f, 640f), new Vector2(480f, 200f));
            }

            // ---- resumo do seu jogo: uma faixa só ----
            int moments = f != null ? d.MomentCountFor(status) : 0;
            var info = UiKit.Panel(root);
            ((RectTransform)info.parent).Bottom(396f, 140f, 30f, 30f);
            InfoCell(info, 0, "SEU PAPEL", StatusShort(status), status == SquadStatus.Titular ? UiKit.GrassDark : status == SquadStatus.Reserva ? UiKit.Hex(0xE0601A) : UiKit.Red);
            InfoCell(info, 1, "LANCES", d.SeasonFinished || f == null ? "–" : moments.ToString(), UiKit.Ink);
            InfoCell(info, 2, "CONFIANÇA", $"{c.coachTrust:0}", UiKit.Ink);
            for (int i = 1; i < 3; i++)
            {
                var sep = UiKit.Image(info, null, new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.15f), "Divisor");
                sep.rectTransform.anchorMin = new Vector2(i / 3f, 0.18f);
                sep.rectTransform.anchorMax = new Vector2(i / 3f, 0.82f);
                sep.rectTransform.sizeDelta = new Vector2(4f, 0f);
            }

            // ---- ações secundárias ----
            var small = UiKit.Node("Atalhos", root).Bottom(252f, 118f, 30f, 30f);
            SmallAction(small, 0, "trophy", "TABELA", Act(g.ShowTable));
            SmallAction(small, 1, "shirt", "UNIFORMES", f != null ? Act(() => _showKits = true) : null);
            SmallAction(small, 2, "star", "JOGADOR", Act(() => _showPlayer = true));

            // ---- ação principal ----
            var main = UiKit.Node("Principal", root).Bottom(50f, 176f, 30f, 30f);
            UiKit.Button(main, "VOLTAR", Btn.White, Act(g.BackToMenu), 48).GetComponent<RectTransform>().Span(0f, 0.32f, 0f, 14f);
            string label;
            System.Action act;
            if (d.SeasonFinished) { label = "ENCERRAR TEMPORADA"; act = g.EndCareerSeason; }
            else if (f == null) { label = "AVANÇAR RODADA"; act = g.SkipCareerRound; }
            else if (moments == 0) { label = "SIMULAR RODADA"; act = g.SkipCareerRound; }
            else { label = status == SquadStatus.Titular ? "JOGAR!" : "ENTRAR NO 2º TEMPO"; act = () => g.PlayCareerMatch(false); }
            UiKit.Button(main, label, Btn.Yellow, Act(act), 66).GetComponent<RectTransform>().Span(0.32f, 1f, 14f, 0f);

            if (_showKits && f != null && opp != null) BuildKitPicker(root, club, opp);
            if (_showPlayer) BuildPlayerCard(root, d);
        }

        /// <summary>Placa do time embaixo do jogador: escudo, sigla, estrelas, posição e uniforme em uso.</summary>
        void TeamPlate(RectTransform root, ClubDef club, float strength, int pos, int side, bool alt)
        {
            var p = UiKit.Panel(root);
            var rt = (RectTransform)p.parent;
            rt.anchorMin = rt.anchorMax = new Vector2(side == 0 ? 0f : 1f, 0f);
            rt.pivot = new Vector2(side == 0 ? 0f : 1f, 0f);
            rt.anchoredPosition = new Vector2(side == 0 ? 30f : -30f, 574f);
            rt.sizeDelta = new Vector2(400f, 180f);
            if (club != null) UiKit.Raw(p, CrestGenerator.Get(club), "Escudo").rectTransform.At(new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(110f, 110f));
            UiKit.Text(p, club != null ? club.shortName : "?", 52, Color.white, TextAnchor.MiddleLeft).rectTransform.Top(14f, 60f, 140f, 12f);
            UiKit.Stars(p, StarsFor(strength), 5, 30f).At(new Vector2(0f, 1f), new Vector2(140f, -90f), new Vector2(170f, 34f));
            UiKit.Text(p, $"{pos}º  ·  uniforme {(alt ? 2 : 1)}", 26, UiKit.Muted, TextAnchor.MiddleLeft).rectTransform.Top(122f, 40f, 140f, 12f);
        }

        void InfoCell(RectTransform panel, int i, string label, string value, Color color)
        {
            var cell = UiKit.Node("Info", panel);
            cell.Column(i, 3, 0f);
            UiKit.Text(cell, label, 26, UiKit.Muted).rectTransform.Top(14f, 38f);
            var v = UiKit.Text(cell, value, 52, color);
            v.rectTransform.Stretch(6f, 48f, 6f, 10f);
            v.color = color;
            FitText(v, 24);
        }

        void SmallAction(RectTransform row, int i, string icon, string label, System.Action onClick)
        {
            var face = UiKit.ButtonBase(row, Btn.White, onClick, "Atalho", out var b);
            ((RectTransform)b.transform).Column(i, 3, 22f);
            b.interactable = onClick != null;
            UiKit.Icon(face, icon, 62f, new Vector2(0f, 0.5f), new Vector2(18f, 2f));
            var t = UiKit.Text(face, label, 32, UiKit.Ink, TextAnchor.MiddleLeft);
            t.rectTransform.Stretch(88f, 0f, 8f, 4f);
            FitText(t, 18);
        }

        // ---------------- Escolha de uniformes (abre ao tocar em UNIFORMES) ----------------

        void BuildKitPicker(RectTransform root, ClubDef ours, ClubDef opp)
        {
            var g = Game;
            var dim = UiKit.Image(root, null, new Color(0f, 0.05f, 0.03f, 0.35f), "Escurecer");
            dim.rectTransform.Stretch(-400f, -600f, -400f, -600f);
            dim.raycastTarget = true;
            // painel na parte de baixo: os jogadores continuam visíveis em cima, trocando de roupa na hora
            var p = UiKit.Panel(root);
            ((RectTransform)p.parent).Bottom(40f, 760f, 24f, 24f);
            UiKit.Ribbon(p.parent, "UNIFORMES").At(new Vector2(0.5f, 1f), new Vector2(0f, 50f), new Vector2(560f, 116f));
            KitColumn(p, 0, ours, ours.ToKit(), true, g.OurAltKit);
            KitColumn(p, 1, opp, opp.ToKit(), false, g.OppAltKit);
            var sep = UiKit.Image(p, null, new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.15f), "Divisor");
            sep.rectTransform.anchorMin = new Vector2(0.5f, 0.3f);
            sep.rectTransform.anchorMax = new Vector2(0.5f, 0.9f);
            sep.rectTransform.sizeDelta = new Vector2(4f, 0f);
            if (g.KitsClash)
                UiKit.Text(p, "As cores estão parecidas: troque um dos uniformes.", 30, UiKit.Red).rectTransform.Bottom(176f, 50f, 30f, 30f);
            UiKit.Button(p, "PRONTO", Btn.Yellow, Act(() => _showKits = false), 54).GetComponent<RectTransform>().Bottom(30f, 130f, 220f, 220f);
        }

        void KitColumn(RectTransform p, int side, ClubDef club, KitDef home, bool ours, bool alt)
        {
            var col = UiKit.Node("Coluna", p);
            col.Span(side * 0.5f, side * 0.5f + 0.5f, 20f, 20f);
            col.offsetMax = new Vector2(col.offsetMax.x, -80f);
            col.offsetMin = new Vector2(col.offsetMin.x, 230f);
            if (club != null) UiKit.Raw(col, CrestGenerator.Get(club), "Escudo").rectTransform.At(new Vector2(0.5f, 1f), new Vector2(-110f, 0f), new Vector2(70f, 70f));
            UiKit.Text(col, club != null ? club.shortName : "?", 42, Color.white, TextAnchor.MiddleLeft).rectTransform.At(new Vector2(0.5f, 1f), new Vector2(60f, 0f), new Vector2(230f, 70f));
            var kits = new[] { home, home.SecondKit() };
            for (int i = 0; i < 2; i++)
            {
                bool sel = (i == 1) == alt;
                int k = i;
                var face = UiKit.ButtonBase(col, sel ? Btn.Yellow : Btn.White, Act(() => Game.SetKit(ours, k == 1)), "Uniforme", out var b);
                ((RectTransform)b.transform).anchorMin = new Vector2(i * 0.5f, 0f);
                ((RectTransform)b.transform).anchorMax = new Vector2(i * 0.5f + 0.5f, 1f);
                ((RectTransform)b.transform).offsetMin = new Vector2(8f, 0f);
                ((RectTransform)b.transform).offsetMax = new Vector2(-8f, -96f);
                KitPreview(face, kits[i]);
                UiKit.Text(face, i == 0 ? "1" : "2", 30, UiKit.Ink).rectTransform.Bottom(8f, 40f);
            }
        }

        /// <summary>Camisa desenhada com a textura do uniforme (padrão + cores) recortada no formato de camisa.</summary>
        void KitPreview(RectTransform parent, KitDef kit)
        {
            var back = UiKit.Image(parent, Icons.Get("shirt"), Color.white, "Contorno");
            back.preserveAspect = true;
            back.rectTransform.Stretch(14f, 10f, 14f, 46f);
            var mask = UiKit.Image(back.transform, Icons.Get("shirt"), Color.white, "Mascara");
            mask.preserveAspect = true;
            mask.rectTransform.Stretch(9f, 9f, 9f, 9f);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var tex = UiKit.Raw(mask.transform, Core.ProceduralTextures.Kit(kit), "Padrao");
            tex.rectTransform.Stretch();
            // short embaixo da camisa
            var shorts = UiKit.Image(parent, UiKit.RoundFlat, kit.shorts, "Calcao");
            shorts.rectTransform.At(new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(70f, 22f));
            shorts.pixelsPerUnitMultiplier = 4f;
        }

        static string StatusShort(SquadStatus s) => s == SquadStatus.Titular ? "TITULAR" : s == SquadStatus.Reserva ? "RESERVA" : "FORA";

        // ======================= Ficha do jogador =======================

        void BuildPlayerCard(RectTransform root, CareerDirector d)
        {
            var c = d.State;
            var p = Modal(root, 1700f, "JOGADOR");
            UiKit.Text(p, $"{c.age} anos  ·  {c.profile}  ·  {d.Club?.name}", 34, UiKit.Cyan).rectTransform.Top(92f, 50f, 30f, 30f);

            var card = UiKit.PlayerCard(p, c.Overall, c.position, c.playerName, Flags.Get(c.nationality ?? "br"),
                d.Club != null ? CrestGenerator.Get(d.Club) : null,
                new[] { ("FIN", c.attributes.finishing), ("PAS", c.attributes.passing), ("FOR", c.attributes.shotPower), ("FRI", c.attributes.composure), ("DRI", c.attributes.dribbling) },
                Portrait());
            card.At(new Vector2(0.5f, 1f), new Vector2(0f, -156f), new Vector2(540f, 620f));

            // ---- linha 1: medidores (moral e confiança) ----
            var meters = UiKit.Node("Medidores", p).Top(812f, 150f, 36f, 36f);
            MeterTile(meters, 0, "MORAL", c.morale, "heart");
            MeterTile(meters, 1, "CONFIANÇA DO TÉCNICO", c.coachTrust, "whistle");
            // ---- linha 2: valor e potencial ----
            var money = UiKit.Node("Valores", p).Top(986f, 150f, 36f, 36f);
            var pr = ScoutService.PotentialRange(c);
            ValueTile(money, 0, "VALOR DE MERCADO", Money(c.marketValue), "coin");
            ValueTile(money, 1, "POTENCIAL", pr.HasValue ? $"{pr.Value.x}–{pr.Value.y}" : "?", "star",
                pr.HasValue ? "segundo o olheiro" : "olheiro avaliando");
            // ---- linha 3: números (temporada em destaque, carreira embaixo) ----
            var nums = UiKit.Node("Numeros", p).Top(1160f, 190f, 36f, 36f);
            NumberTile(nums, 0, "JOGOS", c.seasonApps, c.matchesPlayed);
            NumberTile(nums, 1, "GOLS", c.seasonGoals, c.goals);
            NumberTile(nums, 2, "ASSIST.", c.seasonAssists, c.assists);
            NumberTile(nums, 3, "NOTA", -1, -1, c.seasonApps > 0 ? F1(c.SeasonAverage) : "–");
            UiKit.Text(p, "números grandes = temporada  ·  pequenos = carreira", 26, UiKit.Muted).rectTransform.Top(1358f, 40f, 30f, 30f);
            UiKit.Button(p, "VER MINHA CARREIRA", Btn.Green, Act(() => { _showPlayer = false; Game.OpenCareerStats(); }), 40)
                .GetComponent<RectTransform>().Bottom(176f, 110f, 160f, 160f);

            UiKit.Button(p, "FECHAR", Btn.Yellow, Act(() => _showPlayer = false), 52).GetComponent<RectTransform>().Bottom(36f, 130f, 220f, 220f);
        }

        RectTransform Tile(RectTransform row, int i, int n)
        {
            var cell = UiKit.Node("Bloco", row);
            cell.Column(i, n, 22f);
            var face = UiKit.Panel(cell, UiKit.NavyLight);
            ((RectTransform)face.parent).Stretch();
            return face;
        }

        void MeterTile(RectTransform row, int i, string label, float value, string icon)
        {
            var f = Tile(row, i, 2);
            UiKit.Icon(f, icon, 64f, new Vector2(0f, 1f), new Vector2(14f, -12f));
            UiKit.Text(f, label, 26, UiKit.Muted, TextAnchor.MiddleLeft).rectTransform.Top(14f, 40f, 88f, 12f);
            UiKit.Text(f, $"{value:0}", 46, Color.white, TextAnchor.MiddleLeft).rectTransform.Top(46f, 50f, 88f, 12f);
            var bar = UiKit.Image(f, UiKit.RoundFlat, UiKit.Ink, "Barra");
            bar.rectTransform.Bottom(16f, 26f, 18f, 18f);
            bar.pixelsPerUnitMultiplier = 3f;
            var fill = UiKit.Image(bar.transform, UiKit.RoundFlat, value >= 60f ? UiKit.Grass : value >= 35f ? UiKit.Yellow : UiKit.Red, "Valor");
            fill.pixelsPerUnitMultiplier = 3f;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value / 100f), 1f);
            fill.rectTransform.offsetMin = new Vector2(4f, 4f);
            fill.rectTransform.offsetMax = new Vector2(-4f, -4f);
        }

        void ValueTile(RectTransform row, int i, string label, string value, string icon, string sub = null)
        {
            var f = Tile(row, i, 2);
            UiKit.Icon(f, icon, 76f, new Vector2(0f, 0.5f), new Vector2(14f, 0f));
            UiKit.Text(f, label, 26, UiKit.Muted, TextAnchor.MiddleLeft).rectTransform.Top(16f, 40f, 104f, 12f);
            var v = UiKit.Text(f, value, 50, Color.white, TextAnchor.MiddleLeft);
            v.rectTransform.Top(50f, 56f, 104f, 12f);
            FitText(v, 24);
            if (sub != null) UiKit.Text(f, sub, 22, UiKit.Muted, TextAnchor.MiddleLeft).rectTransform.Top(104f, 30f, 104f, 12f);
        }

        void NumberTile(RectTransform row, int i, string label, int season, int career, string text = null)
        {
            var f = Tile(row, i, 4);
            UiKit.Text(f, label, 26, UiKit.Muted).rectTransform.Top(12f, 36f);
            UiKit.Text(f, text ?? season.ToString(), 64, Color.white).rectTransform.Top(46f, 76f);
            if (career >= 0) UiKit.Text(f, career.ToString(), 28, UiKit.Muted).rectTransform.Top(124f, 40f);
        }

        Texture2D _portrait;
        int _portraitVersion = -1;

        /// <summary>Retrato do seu jogador (refeito quando o visual/uniforme muda).</summary>
        Texture2D Portrait()
        {
            int v = Game.ScreenVersion;
            if (_portrait == null || _portraitVersion != v)
            {
                if (_portrait != null) Core.Obj.Kill(_portrait);
                _portrait = Game.Moment.Hero.RenderPortrait();
                _portraitVersion = v;
            }
            return _portrait;
        }

        void BarRow(RectTransform p, string name, int value, float y)
        {
            var row = UiKit.Node("Atributo", p).Top(y, 68f, 50f, 50f);
            UiKit.Bar(row, name, value, value >= 70 ? UiKit.Green : value >= 50 ? UiKit.Yellow : new Color(1f, 0.55f, 0.2f));
        }

        // ======================= Tabela =======================

        void BuildCareerTable()
        {
            var d = Game.Director;
            if (d == null) { Game.BackToMenu(); return; }
            var root = Screen0("Tabela");
            UiKit.Backdrop(root);
            UiKit.Ribbon(root, $"{d.League?.displayName} {d.Season.year}".ToUpperInvariant())
                .At(new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(820f, 140f));

            var p = UiKit.Panel(root);
            ((RectTransform)p.parent).Stretch(26f, 210f, 26f, 240f);
            var header = UiKit.Node("Cabecalho", p).Top(16f, 60f, 20f, 20f);
            TableCells(header, "#", "CLUBE", "J", "SG", "PTS", UiKit.Cyan, 32, false);

            var box = UiKit.Node("Linhas", p);
            box.Stretch(14f, 84f, 14f, 14f);
            var content = UiKit.ScrollList(box, 6f);
            ((RectTransform)content.parent).Stretch();
            var table = d.Table();
            int n = table.Count;
            var league = d.League;
            for (int i = 0; i < n; i++)
            {
                var r = table[i];
                bool mine = r.clubId == d.State.world.clubId;
                var row = UiKit.Row(content, 84f);
                Color zone = new Color(1f, 1f, 1f, i % 2 == 0 ? 0.06f : 0.02f);
                if (league != null && i < league.promotionSlots) zone = new Color(0.3f, 0.9f, 0.4f, 0.22f);
                if (league != null && i >= n - league.relegationSlots) zone = new Color(1f, 0.35f, 0.3f, 0.22f);
                if (mine) zone = new Color(1f, 0.83f, 0.1f, 0.45f);
                UiKit.Image(row, UiKit.RoundFlat, zone, "Fundo").rectTransform.Stretch();
                var club = d.ClubDef(r.clubId);
                if (club != null)
                {
                    var crest = UiKit.Raw(row, CrestGenerator.Get(club), "Escudo");
                    crest.rectTransform.anchorMin = new Vector2(0.09f, 0.5f);
                    crest.rectTransform.anchorMax = new Vector2(0.09f, 0.5f);
                    crest.rectTransform.sizeDelta = new Vector2(64f, 64f);
                    crest.rectTransform.anchoredPosition = new Vector2(36f, 0f);
                }
                TableCells(row, (i + 1).ToString(), club != null ? club.name : r.clubId, r.played.ToString(), r.GoalDiff.ToString(),
                    r.Points.ToString(), mine ? UiKit.Yellow : Color.white, 34, true);
            }

            var hist = d.State.world.history;
            if (hist.Count > 0)
                UiKit.Text(root, "Última temporada: " + hist[hist.Count - 1], 30, UiKit.Muted).rectTransform.Bottom(196f, 40f, 30f, 30f);
            UiKit.Button(root, "VOLTAR", Btn.Yellow, Act(Game.BackToMenu), 56).GetComponent<RectTransform>().Bottom(40f, 150f, 220f, 220f);
        }

        void TableCells(RectTransform row, string pos, string name, string played, string gd, string pts, Color color, int size, bool crestGap)
        {
            UiKit.Text(row, pos, size, color).rectTransform.Span(0f, 0.08f);
            var n = UiKit.Text(row, name, size, color, TextAnchor.MiddleLeft);
            n.rectTransform.Span(0.08f, 0.66f, crestGap ? 92f : 10f, 0f);
            FitText(n, 18);
            UiKit.Text(row, played, size, color).rectTransform.Span(0.66f, 0.76f);
            UiKit.Text(row, gd, size, color).rectTransform.Span(0.76f, 0.87f);
            UiKit.Text(row, pts, size + 6, color).rectTransform.Span(0.87f, 1f);
        }

        // ======================= Fim de temporada =======================

        void BuildSeasonEnd()
        {
            var g = Game;
            var d = g.Director;
            var s = g.LastSummary;
            if (d == null || s == null) { g.BackToMenu(); return; }
            var root = Screen0("FimTemporada");
            UiKit.Backdrop(root);

            UiKit.Ribbon(root, $"TEMPORADA {s.year}").At(new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(760f, 140f));
            if (s.champion || s.promoted) UiKit.Icon(root, "trophy", 190f, new Vector2(0.5f, 1f), new Vector2(0f, -190f));
            string result = s.champion ? "CAMPEÃO!" : $"{s.position}º LUGAR";
            if (s.promoted) result += "  ·  ACESSO!";
            if (s.relegated) result += "  ·  REBAIXADO";
            var res = UiKit.Title(root, result, 76, s.champion || s.promoted ? UiKit.Yellow : s.relegated ? UiKit.Red : Color.white);
            res.rectTransform.Top(380f, 110f, 30f, 30f);
            FitText(res, 34);
            UiKit.Text(root, s.leagueName, 38, UiKit.Cyan).rectTransform.Top(486f, 56f);

            var stats = UiKit.Node("Numeros", root).Top(560f, 230f, 40f, 40f);
            string[] names = { "Jogos", "Gols", "Assist.", "Nota" };
            string[] vals = { s.apps.ToString(), s.goals.ToString(), s.assists.ToString(), F1(s.averageRating) };
            for (int i = 0; i < 4; i++)
            {
                var cell = UiKit.Node("Estat", stats);
                cell.Column(i, 4, 16f);
                UiKit.StatBox(cell, names[i], vals[i], i == 3);
            }
            UiKit.Text(root, $"Agora você tem {d.State.age} anos  ·  geral {d.State.Overall}", 38, Color.white).rectTransform.Top(740f, 60f);

            var offers = d.State.world.offers;
            if (offers.Count == 0)
            {
                var p = UiKit.Panel(root);
                ((RectTransform)p.parent).Top(830f, 230f, 60f, 60f);
                UiKit.Text(p, "Nenhuma proposta desta vez.\nJogue mais e com nota acima de 6,6 para chamar a atenção dos clubes maiores.",
                    36, Color.white).rectTransform.Stretch(30f, 10f, 30f, 10f);
                UiKit.Button(root, "PRÓXIMA TEMPORADA", Btn.Yellow, Act(g.StayAtClub), 62).GetComponent<RectTransform>().Bottom(60f, 190f, 90f, 90f);
                return;
            }

            UiKit.Text(root, "PROPOSTAS RECEBIDAS", 46, UiKit.Yellow).rectTransform.Top(820f, 70f);
            float y = 900f;
            foreach (var o in offers.ToArray())
            {
                var club = d.ClubDef(o.clubId);
                var pack = WorldRepository.LoadCountry(CareerContext.CountryOf(o.clubId));
                var p = UiKit.Panel(root);
                ((RectTransform)p.parent).Top(y, 210f, 40f, 40f);
                if (club != null)
                    UiKit.Raw(p, CrestGenerator.Get(club), "Escudo").rectTransform.At(new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(140f, 140f));
                var nm = UiKit.Text(p, club?.name ?? o.clubId, 44, Color.white, TextAnchor.MiddleLeft);
                nm.rectTransform.Top(22f, 60f, 180f, 300f);
                FitText(nm, 22);
                var info = UiKit.Text(p, $"{pack?.country.displayName} · reputação {o.reputation}\n{o.reason}", 30, UiKit.Muted, TextAnchor.UpperLeft);
                info.rectTransform.Top(88f, 100f, 180f, 300f);
                var offer = o;
                UiKit.Button(p, "ACEITAR", Btn.Green, Act(() => g.AcceptOffer(offer)), 48).GetComponent<RectTransform>()
                    .At(new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(270f, 140f));
                y += 232f;
            }
            UiKit.Button(root, "FICAR NO CLUBE", Btn.Blue, Act(g.StayAtClub), 54).GetComponent<RectTransform>().Bottom(60f, 170f, 150f, 150f);
        }
    }

    static class UiExt
    {
        public static RectTransform rectTransform(this Component c) => (RectTransform)c.transform;
    }
}
