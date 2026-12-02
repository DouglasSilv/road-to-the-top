using UnityEngine;
using UnityEngine.UI;

namespace RumoAoTopo.UI
{
    /// <summary>Tela das cenas de história: faixas de cinema, caixa de fala, "toque para continuar" e "pular".</summary>
    public sealed partial class GameUi
    {
        void BuildCutscene()
        {
            var cs = Game.Cutscenes;
            var root = Screen0("Cena");
            if (cs == null) return;
            _builtLine = cs.LineVersion;

            // toque em qualquer lugar avança
            var hit = UiKit.Image(root, null, new Color(0f, 0f, 0f, 0f), "Toque");
            hit.rectTransform.Stretch(-400f, -600f, -400f, -600f);
            hit.raycastTarget = true;
            hit.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (cs.Broadcast) cs.Skip(); else cs.Advance(); });

            if (cs.Broadcast)
            {
                // cena de partida: legenda de transmissão (faixa inferior) e "toque para pular"
                UiKit.Shade(root, true, 0.55f).rectTransform.Bottom(-200f, 620f, -400f, -400f);
                UiKit.Text(root, "toque para pular »", 28, UiKit.Muted, TextAnchor.MiddleRight, FontStyle.Bold, false)
                    .rectTransform.Top(40f, 50f, 40f, 40f);
                if (string.IsNullOrEmpty(cs.Line)) return;
                var band = UiKit.Image(root, UiKit.RoundFlat, UiKit.Ink, "Legenda");
                band.pixelsPerUnitMultiplier = 2f;
                band.rectTransform.Bottom(120f, 150f, 40f, 40f);
                var stripe = UiKit.Image(band.transform, UiKit.RoundFlat, UiKit.Yellow, "Faixa");
                stripe.pixelsPerUnitMultiplier = 2f;
                stripe.rectTransform.At(new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(14f, 110f));
                var cap = UiKit.Text(band.transform, cs.Line, 40, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, false);
                cap.rectTransform.Stretch(48f, 10f, 30f, 10f);
                FitText(cap, 24);
                return;
            }

            // faixas de cinema
            UiKit.Image(root, null, Color.black, "FaixaTopo").rectTransform.Top(-600f, 770f, -400f, -400f);
            UiKit.Image(root, null, Color.black, "FaixaBase").rectTransform.Bottom(-600f, 690f, -400f, -400f);

            UiKit.Button(root, "PULAR", Btn.Dark, () => cs.Skip(), 32).GetComponent<RectTransform>()
                .At(new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(200f, 90f));

            if (string.IsNullOrEmpty(cs.Line)) return;
            var p = UiKit.Panel(root, new Color(0.06f, 0.05f, 0.16f, 0.92f));
            ((RectTransform)p.parent).Bottom(70f, 300f, 36f, 36f);
            float top = 26f;
            if (cs.Speaker != null)
            {
                var tag = UiKit.Image(p.parent, UiKit.RoundFlat, UiKit.Yellow, "Quem");
                tag.rectTransform.At(new Vector2(0f, 1f), new Vector2(30f, 34f), new Vector2(Mathf.Max(220f, cs.Speaker.Length * 26f + 60f), 68f));
                tag.pixelsPerUnitMultiplier = 2f;
                UiKit.Text(tag.transform, cs.Speaker, 34, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold, false).rectTransform.Stretch(10f, 0f, 10f, 2f);
                top = 44f;
            }
            var t = UiKit.Text(p, cs.Line, 40, Color.white, cs.Speaker != null ? TextAnchor.UpperLeft : TextAnchor.MiddleCenter,
                cs.Speaker != null ? FontStyle.Bold : FontStyle.Italic, false);
            t.rectTransform.Stretch(36f, top, 36f, 60f);
            t.lineSpacing = 1.1f;
            UiKit.Text(p, "toque para continuar »", 26, UiKit.Muted, TextAnchor.LowerRight, FontStyle.Bold, false).rectTransform.Stretch(30f, 0f, 30f, 16f);
        }
    }
}
