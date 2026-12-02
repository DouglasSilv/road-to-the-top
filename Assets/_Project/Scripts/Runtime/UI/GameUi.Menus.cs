using System;
using System.Collections.Generic;
using RumoAoTopo.CareerSim;
using RumoAoTopo.Core;
using RumoAoTopo.Data;
using UnityEngine;
using UnityEngine.UI;

namespace RumoAoTopo.UI
{
    /// <summary>Tela inicial, histórias, vestiário, treino, opções, prévia de clubes, aviso rápido e anúncio simulado.</summary>
    public sealed partial class GameUi
    {
        bool _showOptions;
        string _story;
        readonly HashSet<string> _readStories = new HashSet<string>();
        Text _notice, _trainTimer;
        /// <summary>A tela de treino foi montada sem sessões (o cronômetro remonta uma única vez quando a sessão volta).</summary>
        bool _trainBuiltEmpty;
        float _noticeUntil;
        int _lockerTab;

        // ======================= Navegação =======================

        void Nav(RectTransform root, int selected)
        {
            var g = Game;
            bool career = g.Career.HasCareer;
            UiKit.PillNav(root, new (string, string, Action)[]
            {
                ("ball", "Início", selected == 0 ? null : Act(g.BackToMenu)),
                ("shirt", "Vestiário", selected == 1 ? null : Act(g.OpenLocker)),
                ("trophy", "Liga", career ? Act(g.ShowTable) : () => Notify("COMECE A CARREIRA")),
                ("star", "Carreira", career ? (selected == 4 ? null : Act(g.OpenCareerStats)) : () => Notify("COMECE A CARREIRA")),
                ("cone", "Treino", selected == 3 ? null : Act(g.OpenTraining)),
            }, selected).Bottom(36f, 160f, 60f, 60f);
        }

        /// <summary>Aviso curto no meio da tela, some sozinho.</summary>
        void Notify(string text)
        {
            if (_notice == null)
            {
                _notice = UiKit.Title(Canvas.transform, "", 64, Color.white);
                _notice.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 200f));
            }
            _notice.transform.SetAsLastSibling();
            _notice.text = text;
            _noticeUntil = Time.unscaledTime + 1.6f;
        }

        void TickNotice()
        {
            if (_trainTimer != null)
            {
                var left = TrainingService.NextIn(Game.Career, DateTime.UtcNow);
                _trainTimer.text = left == TimeSpan.Zero ? "Sessão disponível!" : $"Próxima sessão em {left:hh\\:mm\\:ss}";
                // só remonta na virada "sem sessão -> sessão disponível" (antes comparava a cor do texto, que o painel claro
                // recolore: a tela era remontada a cada quadro e nenhum botão respondia)
                if (_trainBuiltEmpty && left == TimeSpan.Zero && Game.Career.trainingCharges > 0)
                {
                    _trainBuiltEmpty = false;
                    Refresh();
                }
            }
            if (_notice == null) return;
            float t = _noticeUntil - Time.unscaledTime;
            _notice.gameObject.SetActive(t > 0f);
            if (t > 0f)
            {
                var c = _notice.color;
                c.a = Mathf.Clamp01(t / 0.3f);
                _notice.color = c;
                _notice.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01((1.6f - t) / 0.15f));
            }
        }

        // ======================= Tela inicial =======================

        void BuildMainMenu()
        {
            var g = Game;
            var c = g.Career;
            bool career = c.HasCareer;
            var d = career ? g.Director : null;
            var root = Screen0("Inicio");

            ProfileHeader(root, c, d);
            FormStrip(root, c);
            if (career && d != null) Stories(root, c, d);

            // Marcão, o empresário, dá a dica do momento
            UiKit.Mascot(root, MascotMood(c, d), MascotLine(c, d), 170f, 660f).At(new Vector2(0f, 0f), new Vector2(30f, 686f), new Vector2(170f, 170f));

            NextMatchCard(root, c, d);
            Nav(root, 0);

            if (_showOptions) BuildOptions(root);
            if (_showPlayer && d != null) BuildPlayerCard(root, d);
            if (_story != null && d != null) BuildStory(root, c, d, _story);
            if (!string.IsNullOrEmpty(g.Notice) && _builtVersion == g.ScreenVersion) { Notify(g.Notice.ToUpperInvariant()); g.ClearNotice(); }
        }

        static string MascotMood(CareerState c, CareerDirector d)
        {
            if (d == null) return "feliz";
            if (d.NextFixture != null && d.Status == SquadStatus.Titular) return "grita";
            return c.recentRatings.Count > 0 && c.recentRatings[c.recentRatings.Count - 1] >= 7f ? "pisca" : "feliz";
        }

        static string MascotLine(CareerState c, CareerDirector d)
        {
            if (d == null) return "Olha a boa! Bora começar a sua carreira lá na várzea?";
            if (d.SeasonFinished) return "Fim de temporada! Bora ver o balanço e as propostas.";
            var f = d.NextFixture;
            if (f == null) return "Rodada de folga. Aproveita pra treinar!";
            string opp = d.ClubDef(d.OpponentOf(f))?.shortName ?? "o rival";
            switch (d.Status)
            {
                case SquadStatus.Titular: return $"Você é TITULAR contra o {opp}! Bora pro jogo!";
                case SquadStatus.Reserva: return $"Hoje você entra no 2º tempo contra o {opp}. Aproveita cada lance!";
                default: return "Ficou fora dessa. Treina hoje que o técnico vê!";
            }
        }

        void ProfileHeader(RectTransform root, CareerState c, CareerDirector d)
        {
            var row = UiKit.Node("Perfil", root).Top(24f, 124f, 30f, 30f);
            var p = UiKit.Panel(row);
            ((RectTransform)p.parent).Span(0f, 0.8f, 0f, 12f);
            var hit = p.parent.gameObject.AddComponent<Button>();
            hit.onClick.AddListener(() => { if (d != null) Act(() => _showPlayer = true)(); else Notify("COMECE A CARREIRA"); });

            var ring = UiKit.Image(p, UiKit.Circle, UiKit.Yellow, "Geral");
            ring.rectTransform.At(new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(100f, 100f));
            var inner = UiKit.Image(ring.transform, UiKit.Circle, UiKit.Ink, "Fundo");
            inner.rectTransform.Stretch(6f, 6f, 6f, 6f);
            UiKit.Text(inner.transform, c.Overall.ToString(), 46, Color.white).rectTransform.Stretch(0f, 0f, 0f, 4f);

            var name = UiKit.Text(p, c.HasCareer ? c.playerName.ToUpperInvariant() : "NOVO TALENTO", 42, Color.white, TextAnchor.MiddleLeft);
            name.rectTransform.Top(10f, 56f, 128f, 90f);
            if (c.HasCareer)
            {
                var flag = UiKit.Image(p, Flags.Get(c.nationality ?? "br"), Color.white, "Bandeira");
                flag.preserveAspect = true;
                flag.rectTransform.At(new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(66f, 44f));
            }
            FitText(name, 22);
            string sub = d?.Club != null ? $"{d.Club.name}  ·  {c.age} anos" : "Sem clube  ·  16 anos";
            var subT = UiKit.Text(p, sub, 28, UiKit.Muted, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            subT.rectTransform.Top(64f, 44f, 128f, 20f);
            FitText(subT, 16);

            var gear = UiKit.ButtonBase(row, Btn.Dark, Act(() => _showOptions = true), "Opcoes", out var gb);
            ((RectTransform)gb.transform).Span(0.82f, 1f);
            var gi = UiKit.Image(gear, Icons.Get("gear"), Color.white, "Icone");
            gi.preserveAspect = true;
            gi.rectTransform.Stretch(18f, 10f, 18f, 16f);
        }

        void FormStrip(RectTransform root, CareerState c)
        {
            var row = UiKit.Node("Forma", root).Top(168f, 56f, 60f, 60f);
            UiKit.Text(row, "FORMA", 32, UiKit.Cyan, TextAnchor.MiddleLeft).rectTransform.Span(0f, 0.25f);
            for (int i = 0; i < 5; i++)
            {
                int k = c.recentRatings.Count - 5 + i;
                bool has = k >= 0;
                float r = has ? c.recentRatings[k] : 0f;
                var cell = UiKit.Node("Nota", row);
                cell.Span(0.25f + i * 0.15f, 0.25f + (i + 1) * 0.15f, 6f, 6f);
                var chip = UiKit.Image(cell, UiKit.RoundFlat, has ? RatingColor(r) : new Color(1f, 1f, 1f, 0.12f), "Fundo");
                chip.rectTransform.Stretch();
                chip.pixelsPerUnitMultiplier = 2f;
                UiKit.Text(chip.transform, has ? F1(r) : "–", 30, Color.white).rectTransform.Stretch(0f, 0f, 0f, 2f);
            }
        }

        // ---------------- Histórias (técnico, torcida, imprensa, olheiro) ----------------

        void Stories(RectTransform root, CareerState c, CareerDirector d)
        {
            var row = UiKit.Node("Historias", root).Top(250f, 180f, 50f, 50f);
            var items = new (string id, string icon, string label, Color ring)[]
            {
                ("tecnico", "whistle", "Técnico", UiKit.Cyan),
                ("torcida", "heart", "Torcida", UiKit.Magenta),
                ("imprensa", "list", "Imprensa", UiKit.Gold),
                ("olheiro", "star", "Olheiro", UiKit.Yellow),
            };
            for (int i = 0; i < items.Length; i++)
            {
                var it = items[i];
                string key = it.id + ":" + StoryText(it.id, c, d);
                var b = UiKit.Story(row, it.icon, it.label, it.ring, !_readStories.Contains(key), Act(() => { _story = it.id; _readStories.Add(key); }));
                ((RectTransform)b.transform.parent.parent).Column(i, items.Length, 10f);
            }
        }

        string StoryText(string id, CareerState c, CareerDirector d)
        {
            float last = c.recentRatings.Count > 0 ? c.recentRatings[c.recentRatings.Count - 1] : 0f;
            switch (id)
            {
                case "tecnico":
                    switch (d.Status)
                    {
                        case SquadStatus.Titular: return "Você é titular. Mantenha a nota acima de 6,5 e o lugar é seu.";
                        case SquadStatus.Reserva: return "Você entra no segundo tempo. Treine todo dia e aproveite cada minuto em campo.";
                        default: return "Hoje você fica fora. Treine e mostre que merece voltar.";
                    }
                case "torcida":
                    if (c.recentRatings.Count == 0) return "A torcida ainda não te conhece. A primeira impressão é a que fica!";
                    if (last >= 7.5f) return "A arquibancada canta o seu nome! Você virou xodó da torcida.";
                    if (last >= 6.5f) return "A torcida gostou do último jogo. Continue assim!";
                    return "A torcida espera mais de você no próximo jogo.";
                case "imprensa":
                    return $"{d.Club?.name} está em {d.Position}º lugar na {d.League?.displayName}. " +
                           (c.seasonGoals > 0 ? $"Você já marcou {c.seasonGoals} gol(s) na temporada." : "Os jornais esperam o seu primeiro gol.");
                default:
                {
                    var range = ScoutService.PotentialRange(c);
                    if (range == null)
                        return $"Ainda estou te observando. Depois de {Mathf.Max(0, 5 - c.matchesPlayed)} jogo(s) eu digo até onde você pode chegar.";
                    return $"Pelo que vi, seu potencial está entre {range.Value.x} e {range.Value.y}. " +
                           (ScoutService.Level(c) < 2 ? "Com mais jogos eu chego a uma estimativa mais precisa." : "Esta é a minha avaliação final.");
                }
            }
        }

        void BuildStory(RectTransform root, CareerState c, CareerDirector d, string id)
        {
            string title = id == "tecnico" ? "TÉCNICO" : id == "torcida" ? "TORCIDA" : id == "imprensa" ? "IMPRENSA" : "OLHEIRO";
            string icon = id == "tecnico" ? "whistle" : id == "torcida" ? "heart" : id == "imprensa" ? "list" : "star";
            var p = Modal(root, 760f, title);
            UiKit.Icon(p, icon, 170f, new Vector2(0.5f, 1f), new Vector2(0f, -90f));
            var t = UiKit.Text(p, StoryText(id, c, d), 42, Color.white);
            t.rectTransform.Top(280f, 220f, 50f, 50f);
            if (id == "olheiro" && ScoutService.CanCallWithAd(c))
            {
                UiKit.Button(p, "CHAMAR OLHEIRO  (ANÚNCIO)", Btn.Blue, () =>
                {
                    Game.ShowRewarded("olheiro", ok =>
                    {
                        if (ok) { ScoutService.CallWithAd(c); Game.SaveCareer(); }
                        Refresh();
                    });
                }, 38).GetComponent<RectTransform>().Bottom(180f, 120f, 90f, 90f);
            }
            UiKit.Button(p, "FECHAR", Btn.Yellow, Act(() => _story = null), 50).GetComponent<RectTransform>().Bottom(36f, 124f, 240f, 240f);
        }

        // ---------------- Cartão do próximo jogo ----------------

        void NextMatchCard(RectTransform root, CareerState c, CareerDirector d)
        {
            var g = Game;
            var p = UiKit.Panel(root);
            ((RectTransform)p.parent).Bottom(226f, 440f, 36f, 36f);

            if (!c.HasCareer || d == null)
            {
                UiKit.Text(p, "SUA HISTÓRIA COMEÇA AQUI", 32, UiKit.Cyan).rectTransform.Top(26f, 44f);
                var t = UiKit.Text(p, "Peneira num time amador,\nprimeiro contrato e rumo ao topo.", 40, Color.white);
                t.rectTransform.Top(78f, 130f, 30f, 30f);
                UiKit.Button(p, "COMEÇAR CARREIRA", Btn.Yellow, Act(g.OpenCareer), 60).GetComponent<RectTransform>().Bottom(96f, 150f, 40f, 40f);
                Link(p, "ou jogue um amistoso rápido", Act(() => g.StartMatch(false))).Bottom(24f, 56f, 100f, 100f);
                return;
            }

            var f = d.NextFixture;
            if (f == null)
            {
                UiKit.Text(p, d.SeasonFinished ? "TEMPORADA ENCERRADA" : "RODADA DE FOLGA", 50, Color.white).rectTransform.Top(60f, 120f);
                UiKit.Button(p, d.SeasonFinished ? "VER BALANÇO" : "AVANÇAR RODADA", Btn.Yellow,
                    Act(d.SeasonFinished ? (Action)g.EndCareerSeason : g.SkipCareerRound), 58).GetComponent<RectTransform>().Bottom(40f, 150f, 40f, 40f);
                return;
            }

            var opp = d.ClubDef(d.OpponentOf(f));
            int round = Mathf.Min(d.Season.currentRound + 1, d.Season.totalRounds);
            UiKit.Text(p, $"PRÓXIMO JOGO  ·  RODADA {round}", 30, UiKit.Cyan).rectTransform.Top(20f, 44f);
            if (d.Club != null) UiKit.Raw(p, CrestGenerator.Get(d.Club), "Escudo").rectTransform.At(new Vector2(0.22f, 1f), new Vector2(0f, -70f), new Vector2(110f, 110f));
            if (opp != null) UiKit.Raw(p, CrestGenerator.Get(opp), "Escudo").rectTransform.At(new Vector2(0.78f, 1f), new Vector2(0f, -70f), new Vector2(110f, 110f));
            UiKit.Text(p, d.Club?.shortName, 40, Color.white).rectTransform.At(new Vector2(0.22f, 1f), new Vector2(0f, -186f), new Vector2(260f, 50f));
            UiKit.Text(p, opp?.shortName, 40, Color.white).rectTransform.At(new Vector2(0.78f, 1f), new Vector2(0f, -186f), new Vector2(260f, 50f));
            UiKit.Title(p, "VS", 70, Color.white).rectTransform.At(new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(160f, 90f));
            var tag = UiKit.Image(p, UiKit.RoundFlat, UiKit.Magenta, "Etiqueta");
            tag.rectTransform.At(new Vector2(0.5f, 1f), new Vector2(0f, -176f), new Vector2(300f, 52f));
            tag.pixelsPerUnitMultiplier = 2f;
            UiKit.Text(tag.transform, MatchTag(d, f), 28, Color.white).rectTransform.Stretch(6f, 0f, 6f, 2f);

            int n = d.MomentCountFor(d.Status);
            if (n == 0)
                UiKit.Button(p, "SIMULAR RODADA", Btn.Yellow, Act(g.SkipCareerRound), 58).GetComponent<RectTransform>().Bottom(30f, 150f, 40f, 40f);
            else
            {
                UiKit.Button(p, d.Status == SquadStatus.Titular ? $"JOGAR  ·  {n} LANCES" : $"ENTRAR NO 2º TEMPO  ·  {n}", Btn.Yellow,
                    Act(g.OpenCareer), 54).GetComponent<RectTransform>().Bottom(30f, 150f, 40f, 40f);
            }
        }

        static string MatchTag(CareerDirector d, Fixture f)
        {
            int me = d.Position, them = LeagueTable.PositionOf(d.Table(), d.OpponentOf(f));
            if (them == 1) return "CONTRA O LÍDER";
            if (Mathf.Abs(me - them) <= 2) return "DUELO DIRETO";
            return d.IsHome(f) ? "EM CASA" : "FORA DE CASA";
        }

        RectTransform Link(Transform parent, string text, Action onClick)
        {
            var t = UiKit.Text(parent, text, 30, UiKit.Muted, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            t.raycastTarget = true;
            t.gameObject.AddComponent<Button>().onClick.AddListener(() => onClick());
            return t.rectTransform;
        }

        // ======================= Vestiário =======================

        static readonly string[] LockerTabs = { "ROSTO", "CABELO", "CHUTEIRA", "ESTILO" };
        static readonly string[] HairNames = { "Curto", "Topete", "Espetado", "Raspado", "Longo", "Moicano", "Black power", "Coque", "Cacheado" };
        static readonly string[] EyeNames = { "Normal", "Brilho", "Tranquilo", "Focado" };

        void BuildLocker()
        {
            var g = Game;
            var s = g.Career.style;
            var root = Screen0("Vestiario");
            UiKit.Ribbon(root, "VESTIÁRIO", Btn.Purple).At(new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(640f, 130f));

            var p = UiKit.Panel(root);
            ((RectTransform)p.parent).Bottom(220f, 880f, 30f, 30f);
            var tabs = UiKit.Node("Abas", p).Top(20f, 96f, 20f, 20f);
            for (int i = 0; i < LockerTabs.Length; i++)
            {
                int k = i;
                UiKit.Button(tabs, LockerTabs[i], _lockerTab == i ? Btn.Yellow : Btn.Dark, Act(() => _lockerTab = k), 34)
                    .GetComponent<RectTransform>().Column(i, LockerTabs.Length, 12f);
            }

            float y = 140f;
            void Changed() { g.ApplyStyle(); }
            switch (_lockerTab)
            {
                case 0:
                    Label(p, "Pele", y);
                    Swatches(p, y + 52f, PlayerStyle.Skins, s.skin, i => { s.skin = i; Changed(); });
                    y += 170f;
                    Label(p, "Olhos", y);
                    Options(p, y + 52f, EyeNames, s.eyes, i => { s.eyes = i; Changed(); });
                    y += 170f;
                    Label(p, "Sobrancelha", y);
                    Options(p, y + 52f, new[] { "Fina", "Brava", "Grossa" }, s.brows, i => { s.brows = i; Changed(); });
                    y += 170f;
                    Label(p, "Boca e barba", y);
                    Options(p, y + 52f, new[] { "Séria", "Sorriso", "Aberta", s.beard ? "Barba: sim" : "Barba: não" },
                        s.mouth, i => { if (i == 3) s.beard = !s.beard; else s.mouth = i; Changed(); });
                    break;
                case 1:
                    Label(p, "Corte", y);
                    Options(p, y + 52f, HairNames, s.hairStyle, i => { s.hairStyle = i; Changed(); }, 4);
                    y += 410f;
                    Label(p, "Cor", y);
                    Swatches(p, y + 52f, PlayerStyle.HairColors, s.hairColor, i => { s.hairColor = i; Changed(); });
                    break;
                case 2:
                    Label(p, "Cor da chuteira", y);
                    Swatches(p, y + 52f, PlayerStyle.BootColors, s.boots, i => { s.boots = i; Changed(); });
                    y += 190f;
                    UiKit.Text(p, "Mais chuteiras e camisas de treino\nchegam com a loja.", 34, UiKit.Muted).rectTransform.Top(y, 120f, 40f, 40f);
                    break;
                default:
                {
                    Label(p, "Comemoração de gol", y);
                    var names = new string[CelebrationDef.All.Length];
                    int sel = 0;
                    for (int i = 0; i < names.Length; i++)
                    {
                        var def = CelebrationDef.All[i];
                        names[i] = CelebrationUnlocked(def) ? def.displayName : $"{def.displayName}\n<size=22>{def.unlockText}</size>";
                        if (def.id == s.celebration) sel = i;
                    }
                    Options(p, y + 52f, names, sel, i =>
                    {
                        var def = CelebrationDef.All[i];
                        if (!CelebrationUnlocked(def)) { Notify(def.unlock == UnlockKind.Premium ? "EM BREVE NA LOJA" : def.unlockText.ToUpperInvariant()); return; }
                        s.celebration = def.id;
                        Changed();
                    });
                    UiKit.Button(p, "TESTAR", Btn.Blue, Act(g.PreviewCelebration), 32).GetComponent<RectTransform>()
                        .At(new Vector2(1f, 1f), new Vector2(-40f, -y + 6f), new Vector2(220f, 70f));
                    y += 190f;
                    Label(p, "Cobrança de pênalti", y);
                    Options(p, y + 52f, PlayerStyle.SetPieceNames, (int)s.penalty, i => { s.penalty = (SetPieceStyle)i; Changed(); });
                    y += 170f;
                    Label(p, "Cobrança de falta", y);
                    Options(p, y + 52f, PlayerStyle.SetPieceNames, (int)s.freeKick, i => { s.freeKick = (SetPieceStyle)i; Changed(); });
                    y += 150f;
                    UiKit.Text(p, "O jeito de bater é só visual: não muda a chance de gol.", 28, UiKit.Muted).rectTransform.Top(y, 50f, 30f, 30f);
                    break;
                }
            }
            Nav(root, 1);
        }

        bool CelebrationUnlocked(CelebrationDef def) =>
            def.unlock == UnlockKind.Free || (def.unlock == UnlockKind.Milestone && Game.Career.goals >= 10);

        /// <summary>Linha de botões de opção (quebra em várias linhas a cada <paramref name="perRow"/>).</summary>
        void Options(RectTransform p, float y, string[] names, int selected, Action<int> pick, int perRow = 4)
        {
            int rows = (names.Length + perRow - 1) / perRow;
            for (int r = 0; r < rows; r++)
            {
                var row = UiKit.Node("Opcoes", p).Top(y + r * 118f, 104f, 40f, 40f);
                int count = Mathf.Min(perRow, names.Length - r * perRow);
                for (int k = 0; k < count; k++)
                {
                    int i = r * perRow + k;
                    UiKit.Button(row, names[i], i == selected ? Btn.Yellow : Btn.Dark, Act(() => pick(i)), 30)
                        .GetComponent<RectTransform>().Span(k / (float)perRow, (k + 1) / (float)perRow, 8f, 8f);
                }
            }
        }

        void Swatches(RectTransform p, float y, Color[] colors, int selected, Action<int> pick)
        {
            var row = UiKit.Node("Cores", p).Top(y, 104f, 40f, 40f);
            for (int i = 0; i < colors.Length; i++)
            {
                int k = i;
                var cell = UiKit.Node("Cor", row);
                cell.Column(i, colors.Length, 14f);
                if (i == selected)
                    UiKit.Image(cell, UiKit.Circle, UiKit.Yellow, "Selecao").rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104f, 104f));
                var sw = UiKit.Image(cell, UiKit.Circle, Color.white, "Borda");
                sw.raycastTarget = true;
                sw.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86f, 86f));
                var fill = UiKit.Image(sw.transform, UiKit.Circle, colors[i], "Cor");
                fill.rectTransform.Stretch(5f, 5f, 5f, 5f);
                sw.gameObject.AddComponent<Button>().onClick.AddListener(() => Act(() => pick(k))());
            }
        }

        // ======================= Treino =======================

        void BuildTraining()
        {
            var g = Game;
            var c = g.Career;
            var root = Screen0("Treino");
            UiKit.Backdrop(root);
            UiKit.Ribbon(root, "TREINO DO DIA", Btn.Green).At(new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(680f, 130f));
            if (!c.HasCareer)
            {
                UiKit.Text(root, "Comece a carreira para treinar.", 44, Color.white).rectTransform.Top(400f, 100f);
                Nav(root, 4);
                return;
            }

            TrainingService.Refill(c, DateTime.UtcNow);
            var top = UiKit.Panel(root);
            ((RectTransform)top.parent).Top(190f, 250f, 40f, 40f);
            UiKit.Text(top, "SESSÕES", 32, UiKit.Cyan).rectTransform.Top(18f, 44f);
            for (int i = 0; i < TrainingService.MaxCharges; i++)
            {
                var dot = UiKit.Image(top, Icons.Get("bolt"), i < c.trainingCharges ? Color.white : new Color(1f, 1f, 1f, 0.18f), "Carga");
                dot.preserveAspect = true;
                dot.rectTransform.At(new Vector2(0.5f, 1f), new Vector2((i - 1) * 130f, -70f), new Vector2(110f, 110f));
            }
            _trainTimer = UiKit.Text(top, "", 32, c.trainingCharges > 0 ? UiKit.Yellow : Color.white);
            _trainBuiltEmpty = c.trainingCharges <= 0;
            _trainTimer.rectTransform.Bottom(14f, 44f);

            UiKit.Mascot(root, c.trainingCharges > 0 ? "grita" : "pisca",
                c.trainingCharges > 0 ? "Treino é a boa: cada sessão vale +1!" : "Descansa um pouco, craque. Já já tem mais treino!", 140f, 560f)
                .At(new Vector2(0f, 0f), new Vector2(30f, 200f), new Vector2(140f, 140f));
            var range = ScoutService.PotentialRange(c);
            UiKit.Text(root, range != null ? $"Seu potencial: {range.Value.x}–{range.Value.y} (olheiro)" : "Potencial: ? (o olheiro ainda está avaliando)",
                30, UiKit.Muted).rectTransform.Top(458f, 50f, 40f, 40f);

            int nf = TrainingService.FocusNames.Length;
            var list = UiKit.Node("Focos", root).Top(520f, nf * 158f, 40f, 40f);
            string[] icons = { "ball", "list", "bolt", "heart", "star" };
            for (int i = 0; i < nf; i++)
            {
                var f = (TrainingFocus)i;
                var card = UiKit.Panel(list);
                ((RectTransform)card.parent).Top(i * 158f, 142f);
                UiKit.Icon(card, icons[i], 100f, new Vector2(0f, 0.5f), new Vector2(24f, 0f));
                UiKit.Text(card, TrainingService.FocusNames[i], 42, Color.white, TextAnchor.MiddleLeft).rectTransform.Top(14f, 56f, 150f, 300f);
                int v = TrainingService.Value(c, f);
                UiKit.Text(card, $"Atual: {v}", 30, UiKit.Muted, TextAnchor.MiddleLeft, FontStyle.Bold, false).rectTransform.Top(74f, 46f, 150f, 300f);
                var b = UiKit.Button(card, "+1  TREINAR", Btn.Yellow, Act(() => g.Train(f)), 38);
                b.GetComponent<RectTransform>().At(new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(280f, 104f));
                b.interactable = c.trainingCharges > 0;
            }
            Nav(root, 4);
        }

        void Label(RectTransform parent, string text, float y)
        {
            UiKit.Text(parent, text.ToUpperInvariant(), 32, UiKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold, false)
                .rectTransform.Top(y, 50f, 48f, 40f);
        }

        // ======================= Prévia de clubes =======================

        void BuildClubs()
        {
            var g = Game;
            var root = Screen0("Clubes");
            UiKit.Backdrop(root);

            var head = UiKit.Node("Pais", root).Top(40f, 130f, 30f, 30f);
            UiKit.Button(head, "<", Btn.Blue, Act(() => g.ChangeCountry(-1)), 64).GetComponent<RectTransform>().Span(0f, 0.16f);
            UiKit.Ribbon(head, g.Country != null ? g.Country.country.displayName.ToUpperInvariant() : "?").Span(0.18f, 0.82f);
            UiKit.Button(head, ">", Btn.Blue, Act(() => g.ChangeCountry(1)), 64).GetComponent<RectTransform>().Span(0.84f, 1f);

            if (g.Country == null)
            {
                UiKit.Text(root, "Não foi possível carregar os dados (veja o Console).", 40, Color.white).rectTransform.Top(400f, 100f);
                UiKit.Button(root, "VOLTAR", Btn.Yellow, Act(g.BackToMenu), 56).GetComponent<RectTransform>().Bottom(50f, 160f, 200f, 200f);
                return;
            }

            var leagues = g.Country.country.leagues;
            g.SelectedLeague = Mathf.Clamp(g.SelectedLeague, 0, leagues.Length - 1);
            var tabs = UiKit.Node("Ligas", root).Top(195f, 104f, 30f, 30f);
            for (int i = 0; i < leagues.Length; i++)
            {
                int k = i;
                UiKit.Button(tabs, leagues[i].displayName, g.SelectedLeague == i ? Btn.Yellow : Btn.Dark, Act(() => g.SelectedLeague = k), 36)
                    .GetComponent<RectTransform>().Column(i, leagues.Length, 16f);
            }
            UiKit.Text(root, g.DataErrors.Count > 0 ? $"{g.DataErrors.Count} problema(s) nos dados: veja o Console" : $"PAÍS {g.CountryIndex + 1} DE {g.CountryCount}",
                32, g.DataErrors.Count > 0 ? UiKit.Red : UiKit.Cyan).rectTransform.Top(310f, 50f);

            var listBox = UiKit.Node("ListaClubes", root);
            listBox.Stretch(26f, 370f, 26f, 230f);
            var content = UiKit.ScrollList(listBox, 26f);
            ((RectTransform)content.parent).Stretch();
            var league = leagues[g.SelectedLeague];
            const int cols = 3;
            RectTransform row = null;
            for (int k = 0; k < league.clubIds.Length; k++)
            {
                if (k % cols == 0) row = UiKit.Row(content, 340f);
                var club = WorldRepository.FindClub(g.Country, league.clubIds[k]);
                if (club == null) continue;
                var face = UiKit.ButtonBase(row, Btn.White, Act(() => g.SelectClub(club)), "Clube", out var card);
                ((RectTransform)card.transform).Column(k % cols, cols, 22f);
                UiKit.Raw(face, CrestGenerator.Get(club), "Escudo").rectTransform.At(new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(150f, 150f));
                UiKit.Text(face, club.shortName, 46, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold, false).rectTransform.Top(168f, 54f, 8f, 8f);
                var nm = UiKit.Text(face, club.name, 28, new Color(0.3f, 0.3f, 0.55f), TextAnchor.UpperCenter, FontStyle.Bold, false);
                nm.rectTransform.Top(222f, 80f, 12f, 12f);
                FitText(nm, 16);
            }

            UiKit.Button(root, "VOLTAR", Btn.Yellow, Act(g.BackToMenu), 56).GetComponent<RectTransform>().Bottom(50f, 160f, 220f, 220f);
            if (g.SelectedClub != null) BuildSquad(root, g.SelectedClub);
        }

        void BuildSquad(RectTransform root, ClubDef c)
        {
            var g = Game;
            var p = Modal(root, 1720f, "ELENCO");
            UiKit.Raw(p, CrestGenerator.Get(c), "Escudo").rectTransform.At(new Vector2(0f, 1f), new Vector2(34f, -96f), new Vector2(150f, 150f));
            var name = UiKit.Text(p, c.name, 50, Color.white, TextAnchor.MiddleLeft);
            name.rectTransform.Top(100f, 70f, 210f, 30f);
            FitText(name, 26);
            UiKit.Text(p, $"{c.city} · {c.stadiumName}\nReputação {c.reputation} · orçamento {Money(c.budget)}", 30, UiKit.Muted,
                TextAnchor.UpperLeft, FontStyle.Bold, true).rectTransform.Top(172f, 90f, 210f, 30f);
            UiKit.Text(p, "POT = potencial oculto (no jogo só aparece pelos olheiros)", 28, UiKit.Cyan).rectTransform.Top(270f, 44f, 30f, 30f);

            var box = UiKit.Node("Elenco", p);
            box.Stretch(30f, 324f, 30f, 190f);
            var content = UiKit.ScrollList(box, 6f);
            ((RectTransform)content.parent).Stretch();
            var squad = g.SelectedSquad;
            if (squad != null)
                for (int i = 0; i < squad.Count; i++)
                {
                    var pl = squad[i];
                    var row = UiKit.Row(content, 76f);
                    if (i % 2 == 0) UiKit.Image(row, UiKit.RoundFlat, new Color(1f, 1f, 1f, 0.07f), "Zebra").rectTransform.Stretch();
                    UiKit.Text(row, pl.shirtNumber.ToString(), 40, UiKit.Yellow).rectTransform.Span(0f, 0.08f);
                    UiKit.Text(row, pl.role.ToString(), 30, UiKit.Cyan).rectTransform.Span(0.08f, 0.18f);
                    var n = UiKit.Text(row, pl.displayName, 34, Color.white, TextAnchor.MiddleLeft);
                    n.rectTransform.Span(0.19f, 0.6f);
                    FitText(n, 18);
                    UiKit.Text(row, $"{pl.age}a", 32, UiKit.Muted).rectTransform.Span(0.6f, 0.7f);
                    UiKit.Text(row, pl.overall.ToString(), 44, Color.white).rectTransform.Span(0.7f, 0.83f);
                    UiKit.Text(row, $"POT {pl.potential}", 28, UiKit.Muted).rectTransform.Span(0.83f, 1f);
                }

            UiKit.Button(p, "FECHAR", Btn.Yellow, Act(() => g.SelectClub(null)), 52).GetComponent<RectTransform>().Bottom(36f, 130f, 220f, 220f);
        }

        // ======================= Anúncio simulado =======================

        void BuildAd()
        {
            var root = UiKit.Node("Anuncio", _column).Stretch();
            var bg = UiKit.Image(root, null, new Color(0f, 0f, 0f, 0.94f), "Fundo");
            bg.rectTransform.Stretch(-400f, -600f, -400f, -600f);
            bg.raycastTarget = true;
            UiKit.Icon(root, "tv", 220f, new Vector2(0.5f, 0.78f), Vector2.zero);
            UiKit.Text(root, "ANÚNCIO RECOMPENSADO\n<size=34>(simulado)</size>", 56, Color.white).rectTransform.At(new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(1000f, 200f));
            _adCountdown = UiKit.Title(root, "", 220);
            _adCountdown.rectTransform.At(new Vector2(0.5f, 0.48f), Vector2.zero, new Vector2(600f, 280f));
            UiKit.Text(root, "Na versão final, aqui entra o AdMob.\nAo terminar, você ganha a recompensa.", 36, UiKit.Muted)
                .rectTransform.At(new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(1000f, 140f));
            UiKit.Button(root, "Fechar sem recompensa", Btn.Dark, Act(Game.Ads.Cancel), 40).GetComponent<RectTransform>().Bottom(80f, 140f, 180f, 180f);
        }
    }
}
