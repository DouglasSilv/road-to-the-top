using RumoAoTopo.CareerSim;
using UnityEngine;
using UnityEngine.UI;

namespace RumoAoTopo.UI
{
    /// <summary>Jornal "O Boleiro": aparece depois da partida quando o jogo rende manchete.</summary>
    public sealed partial class GameUi
    {
        static readonly Color Paper = UiKit.Hex(0xF4EEDC);
        static readonly Color PaperInk = UiKit.Hex(0x1E1B16);

        void BuildNewspaper()
        {
            var g = Game;
            var a = g.LastNews;
            var root = Screen0("Jornal");
            UiKit.Backdrop(root);
            if (a == null) { g.CloseNewspaper(); return; }

            // folha de jornal, levemente torta, com sombra dura
            var sheet = UiKit.Image(root, UiKit.RoundFlat, UiKit.Ink, "Folha");
            sheet.rectTransform.At(new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(980f, 1460f));
            sheet.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -1.6f);
            sheet.pixelsPerUnitMultiplier = 4f;
            var shadow = sheet.gameObject.AddComponent<Shadow>();
            shadow.effectColor = UiKit.Ink;
            shadow.effectDistance = new Vector2(10f, -12f);
            var paper = UiKit.Image(sheet.transform, UiKit.RoundFlat, Paper, "Papel");
            paper.rectTransform.Stretch(UiKit.Line, UiKit.Line, UiKit.Line, UiKit.Line);
            paper.pixelsPerUnitMultiplier = 4f;
            var p = paper.rectTransform;

            // cabeçalho do jornal
            Ink(p, Newspaper.Name, 92, TextAnchor.MiddleCenter).rectTransform.Top(24f, 110f, 30f, 30f);
            Rule(p, 136f, 6f);
            var d = g.Director;
            string date = d != null ? $"Edição de segunda  ·  temporada {d.Season.year}  ·  rodada {Mathf.Max(1, d.Season.currentRound)}" : "Edição extra";
            Ink(p, date, 26, TextAnchor.MiddleCenter).rectTransform.Top(146f, 40f, 30f, 30f);
            Rule(p, 190f, 2f);

            // chapéu (kicker) + manchete
            var kick = UiKit.Image(p, null, a.tone < 0 ? UiKit.Red : a.tone > 0 ? UiKit.Orange : UiKit.Grass, "Chapeu");
            kick.rectTransform.At(new Vector2(0f, 1f), new Vector2(40f, -208f), new Vector2(Mathf.Max(200f, a.kicker.Length * 24f + 50f), 50f));
            var kt = UiKit.Text(kick.transform, a.kicker, 30, Color.white);
            kt.rectTransform.Stretch(8f, 0f, 8f, 2f);
            var head = Ink(p, a.headline, 88, TextAnchor.UpperLeft);
            head.rectTransform.Top(268f, 190f, 40f, 40f);
            FitText(head, 46);
            head.lineSpacing = 0.9f;

            // foto grande de página inteira: o seu jogador no gramado, com a torcida ao fundo
            var frame = UiKit.Image(p, null, PaperInk, "Foto");
            frame.rectTransform.Top(470f, 520f, 40f, 40f);
            var photo = UiKit.Raw(frame.transform, NewsPhoto(a.tone), "Imagem");
            photo.rectTransform.Stretch(5f, 5f, 5f, 5f);
            var capBg = UiKit.Image(frame.transform, null, new Color(PaperInk.r, PaperInk.g, PaperInk.b, 0.72f), "Legenda");
            capBg.rectTransform.Bottom(5f, 54f, 5f, 5f);
            var cap = UiKit.Text(capBg.transform, $"{g.Career.playerName} no jogo de ontem.", 26, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            cap.rectTransform.Stretch(18f, 0f, 160f, 0f);
            var credit = UiKit.Text(capBg.transform, "FOTO: O BOLEIRO", 20, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleRight, FontStyle.Bold, false);
            credit.rectTransform.Stretch(0f, 0f, 16f, 0f);

            // linha fina + matéria em duas colunas
            var sub = Ink(p, a.subtitle, 34, TextAnchor.UpperLeft);
            sub.rectTransform.Top(1004f, 100f, 40f, 40f);
            FitText(sub, 24);
            Rule(p, 1108f, 2f);
            SplitColumns(a.body, out string colA, out string colB);
            var bodyA = Ink(p, colA, 29, TextAnchor.UpperLeft);
            bodyA.rectTransform.At(new Vector2(0f, 1f), new Vector2(40f, -1122f), new Vector2(430f, 300f));
            bodyA.rectTransform.pivot = new Vector2(0f, 1f);
            bodyA.lineSpacing = 1.1f;
            var bodyB = Ink(p, colB, 29, TextAnchor.UpperLeft);
            bodyB.rectTransform.At(new Vector2(0f, 1f), new Vector2(500f, -1122f), new Vector2(430f, 300f));
            bodyB.rectTransform.pivot = new Vector2(0f, 1f);
            bodyB.lineSpacing = 1.1f;
            var colRule = UiKit.Image(p, null, new Color(PaperInk.r, PaperInk.g, PaperInk.b, 0.3f), "Coluna");
            colRule.rectTransform.At(new Vector2(0f, 1f), new Vector2(484f, -1122f), new Vector2(3f, 280f));
            colRule.rectTransform.pivot = new Vector2(0f, 1f);

            // Marcão comenta
            string say = a.tone > 0 ? "Olha a boa! Saiu no jornal! Isso vale moral." : a.tone < 0 ? "Calma, craque. Jornal de hoje embrulha peixe amanhã!" : "Tá todo mundo de olho em você!";
            UiKit.Mascot(root, a.tone > 0 ? "grita" : a.tone < 0 ? "pisca" : "feliz", say, 150f, 620f)
                .At(new Vector2(0f, 0f), new Vector2(30f, 210f), new Vector2(150f, 150f));
            UiKit.Button(root, "CONTINUAR", Btn.Yellow, Act(g.CloseNewspaper), 54).GetComponent<RectTransform>().Bottom(50f, 140f, 220f, 220f);
        }

        Texture2D _newsPhoto;
        int _newsPhotoVersion = -1;

        /// <summary>Foto da matéria (renderizada uma vez por edição).</summary>
        Texture2D NewsPhoto(int tone)
        {
            if (_newsPhoto == null || _newsPhotoVersion != Game.ScreenVersion)
            {
                if (_newsPhoto != null) Core.Obj.Kill(_newsPhoto);
                _newsPhoto = World.PressPhoto.Render(Game.Moment.Hero, tone);
                _newsPhotoVersion = Game.ScreenVersion;
            }
            return _newsPhoto;
        }

        /// <summary>Divide o texto em duas colunas mais ou menos iguais, sem quebrar frases.</summary>
        static void SplitColumns(string body, out string a, out string b)
        {
            body = body ?? "";
            int mid = body.Length / 2;
            int cut = body.IndexOf(". ", mid);
            if (cut < 0) cut = body.LastIndexOf(". ", mid);
            if (cut < 0) { a = body; b = ""; return; }
            a = body.Substring(0, cut + 1).Trim();
            b = body.Substring(cut + 1).Trim();
        }

        Text Ink(RectTransform p, string text, int size, TextAnchor align)
        {
            var t = UiKit.Text(p, text, size, PaperInk, align, FontStyle.Bold, false);
            t.color = PaperInk;
            return t;
        }

        void Rule(RectTransform p, float y, float h)
        {
            var r = UiKit.Image(p, null, PaperInk, "Linha");
            r.rectTransform.Top(y, h, 30f, 30f);
        }
    }
}
