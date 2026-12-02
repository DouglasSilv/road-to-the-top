using System;
using UnityEngine;
using UnityEngine.UI;

namespace RumoAoTopo.UI
{
    /// <summary>Menu principal (Continuar, Novo jogo, Opções) e o painel de opções (idioma, gráficos, som, vibração).</summary>
    public sealed partial class GameUi
    {
        bool _confirmNew;

        void BuildTitle()
        {
            var g = Game;
            var root = Screen0("MenuPrincipal");
            UiKit.Shade(root, false, 0.75f).rectTransform.Top(-200f, 760f, -400f, -400f);
            UiKit.Shade(root, true, 0.9f).rectTransform.Bottom(-200f, 1050f, -400f, -400f);

            var logo = UiKit.Title(root, "RUMO AO TOPO", 150);
            logo.rectTransform.Top(120f, 200f, 20f, 20f);
            FitText(logo, 80);
            UiKit.Text(root, L.T("DA VÁRZEA À SELEÇÃO"), 42, UiKit.Yellow).rectTransform.Top(320f, 60f);

            float y = 560f;
            if (g.HasSave)
            {
                var c = g.Career;
                var card = UiKit.Panel(root);
                ((RectTransform)card.parent).Bottom(y + 2f * 170f + 30f, 130f, 90f, 90f);
                var who = UiKit.Text(card, $"{c.playerName.ToUpperInvariant()}  ·  {c.Overall} OVR", 40, Color.white, TextAnchor.MiddleLeft);
                who.rectTransform.Stretch(30f, 10f, 30f, 60f);
                FitText(who, 22);
                var club = g.Director?.Club?.name ?? new CareerSim.CareerDirector(c).Club?.name ?? "";
                UiKit.Text(card, club, 30, UiKit.Muted, TextAnchor.MiddleLeft, FontStyle.Bold, false).rectTransform.Stretch(30f, 64f, 30f, 10f);
                UiKit.Button(root, L.T("CONTINUAR"), Btn.Yellow, Act(g.ContinueGame), 64).GetComponent<RectTransform>().Bottom(y + 170f, 150f, 90f, 90f);
            }
            UiKit.Button(root, L.T("NOVO JOGO"), g.HasSave ? Btn.Green : Btn.Yellow, Act(() =>
            {
                if (g.HasSave) _confirmNew = true;
                else g.NewGame();
            }), 58).GetComponent<RectTransform>().Bottom(y, 150f, 90f, 90f);
            UiKit.Button(root, L.T("OPÇÕES"), Btn.Dark, Act(() => _showOptions = true), 50).GetComponent<RectTransform>().Bottom(y - 170f, 130f, 160f, 160f);

            UiKit.Mascot(root, "feliz", g.HasSave ? L.T("Bora continuar a subida, craque?") : L.T("Eu sou o Marcão, seu empresário. Vamos montar essa carreira!"), 170f, 640f)
                .At(new Vector2(0f, 0f), new Vector2(40f, 120f), new Vector2(170f, 170f));

            if (_confirmNew)
            {
                var p = Modal(root, 640f, L.T("NOVO JOGO"));
                var t = UiKit.Text(p, L.T("Começar do zero? A carreira salva será apagada (o visual do jogador continua)."), 40, Color.white);
                t.rectTransform.Top(120f, 220f, 50f, 50f);
                var row = UiKit.Node("Botoes", p).Bottom(50f, 130f, 40f, 40f);
                UiKit.Button(row, L.T("CANCELAR"), Btn.Dark, Act(() => _confirmNew = false), 44).GetComponent<RectTransform>().Column(0, 2, 24f);
                UiKit.Button(row, L.T("APAGAR E COMEÇAR"), Btn.Red, Act(() => { _confirmNew = false; g.NewGame(); }), 38).GetComponent<RectTransform>().Column(1, 2, 24f);
            }
            if (_showOptions) BuildOptions(root);
        }

        // ======================= Opções =======================

        void BuildOptions(RectTransform root)
        {
            var g = Game;
            bool inGame = g.CurrentScreen != GameScreen.Title;
            var p = Modal(root, inGame ? 1240f : 1060f, L.T("OPÇÕES"));
            float y = 110f;

            OptionRow(p, L.T("IDIOMA"), y, new[] { "PORTUGUÊS", "ENGLISH", "ESPAÑOL" }, (int)GameSettings.Language,
                i => GameSettings.SetLanguage((Language)i));
            y += 190f;
            OptionRow(p, L.T("GRÁFICOS"), y, new[] { L.T("BAIXO"), L.T("MÉDIO"), L.T("ALTO") }, (int)GameSettings.Graphics,
                i => GameSettings.SetGraphics((GraphicsQuality)i));
            y += 190f;
            OptionRow(p, L.T("SOM"), y, new[] { L.T("LIGADO"), L.T("DESLIGADO") }, GameSettings.Sound ? 0 : 1, i => GameSettings.SetSound(i == 0));
            y += 190f;
            OptionRow(p, L.T("VIBRAÇÃO"), y, new[] { L.T("LIGADA"), L.T("DESLIGADA") }, GameSettings.Vibration ? 0 : 1, i =>
            {
                GameSettings.SetVibration(i == 0);
                Haptics.Light();
            });
            y += 200f;

            if (inGame)
            {
                var row = UiKit.Node("Extras", p).Top(y, 124f, 40f, 40f);
                var noAds = UiKit.Button(row, g.NoAds ? L.T("SEM ANÚNCIOS ✓") : L.T("SEM ANÚNCIOS"), Btn.Purple,
                    Act(() => { if (!g.NoAds) g.BuyNoAds(); }), 34);
                noAds.GetComponent<RectTransform>().Column(0, 2, 24f);
                noAds.interactable = !g.NoAds;
                UiKit.Button(row, L.T("MENU PRINCIPAL"), Btn.Blue, Act(() => { _showOptions = false; g.OpenTitle(); }), 34)
                    .GetComponent<RectTransform>().Column(1, 2, 24f);
            }
            UiKit.Button(p, L.T("FECHAR"), Btn.Yellow, Act(() => _showOptions = false), 50).GetComponent<RectTransform>().Bottom(40f, 124f, 220f, 220f);
        }

        /// <summary>Rótulo + botões de escolha única (o escolhido fica amarelo).</summary>
        void OptionRow(RectTransform parent, string label, float y, string[] options, int selected, Action<int> pick)
        {
            UiKit.Text(parent, label, 32, UiKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold, false).rectTransform.Top(y, 50f, 48f, 40f);
            var row = UiKit.Node("Opcoes_" + label, parent).Top(y + 56f, 110f, 40f, 40f);
            for (int i = 0; i < options.Length; i++)
            {
                int k = i;
                var b = UiKit.Button(row, options[i], i == selected ? Btn.Yellow : Btn.Dark, Act(() => { pick(k); Sfx.Play(SfxId.Click); }), 32);
                b.GetComponent<RectTransform>().Column(i, options.Length, 16f);
            }
        }
    }
}
