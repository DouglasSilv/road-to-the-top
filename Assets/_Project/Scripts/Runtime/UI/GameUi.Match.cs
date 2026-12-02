using System.Collections.Generic;
using RumoAoTopo.Gameplay;
using RumoAoTopo.MatchFlow;
using UnityEngine;
using UnityEngine.UI;

namespace RumoAoTopo.UI
{
    /// <summary>Telas da partida: HUD limpo do lance (placar, marcador, força, cena da batida) e fim de jogo.</summary>
    public sealed partial class GameUi
    {
        // referências vivas do HUD do lance
        Text _percent, _percentZone, _toast, _scoreText, _hint, _feedback, _contactHint, _trickText;
        Image _flash;
        RectTransform _percentRt, _momentRoot, _heroMarker, _timingRing, _strikeDot, _undoRing;
        readonly List<Transform> _mateData = new List<Transform>();
        readonly List<RectTransform> _mateArrows = new List<RectTransform>();
        float _toastSince;
        string _lastToast;

        /// <summary>
        /// Camada de tela inteira (fora da área segura) para elementos presos ao 3D: posição = fração da tela x tamanho.
        /// Funciona igual em qualquer modo de canvas.
        /// </summary>
        RectTransform _worldLayer;

        RectTransform WorldLayer()
        {
            if (_worldLayer != null) return _worldLayer;
            _worldLayer = UiKit.Node("Presos3D", _canvasRt);
            _worldLayer.Stretch();
            _worldLayer.SetSiblingIndex(0);
            return _worldLayer;
        }

        /// <summary>Ponto do mundo -> posição na camada (origem embaixo à esquerda).</summary>
        Vector2 ToLayer(Camera cam, Vector3 world, out bool inFront)
        {
            var vp = cam.WorldToViewportPoint(world);
            inFront = vp.z > 0f;
            var size = _canvasRt.rect.size;
            return new Vector2(vp.x * size.x, vp.y * size.y);
        }

        void ClearMomentRefs()
        {
            _percent = _percentZone = _toast = _scoreText = _hint = _feedback = _contactHint = _trickText = null;
            _flash = null;
            _percentRt = _momentRoot = _heroMarker = _timingRing = _strikeDot = _undoRing = null;
            _mateArrows.Clear();
            _lastToast = null;
        }

        // Sem tela entre os lances: o jogo segue direto (o placar e o minuto ficam no topo do lance).
        void BuildInterlude() => Screen0("Intervalo");

        // ======================= HUD do lance =======================

        void BuildMoment()
        {
            var m = Game.Moment;
            var s = Game.Session;
            var root = Screen0("Lance");
            _momentRoot = root;

            // placar compacto no topo
            var bar = UiKit.Image(root, UiKit.RoundFlat, UiKit.Ink, "Placar");
            bar.pixelsPerUnitMultiplier = 2f;
            bar.rectTransform.At(new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(720f, 92f));
            var home = UiKit.Text(bar.transform, Abbr(s.State.homeName), 38, Color.white, TextAnchor.MiddleRight, FontStyle.Bold, false);
            home.rectTransform.Span(0f, 0.36f, 10f, 10f);
            var box = UiKit.Image(bar.transform, UiKit.RoundFlat, UiKit.Yellow, "Gols");
            box.pixelsPerUnitMultiplier = 2f;
            box.rectTransform.Span(0.36f, 0.64f, 4f, 4f);
            box.rectTransform.offsetMin = new Vector2(box.rectTransform.offsetMin.x, 10f);
            box.rectTransform.offsetMax = new Vector2(box.rectTransform.offsetMax.x, -10f);
            _scoreText = UiKit.Text(box.transform, "", 46, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            _scoreText.rectTransform.Stretch();
            var away = UiKit.Text(bar.transform, Abbr(s.State.awayName), 38, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            away.rectTransform.Span(0.64f, 0.86f, 10f, 4f);
            var min = UiKit.Text(bar.transform, s.State.minute + "'", 34, UiKit.Green, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            min.rectTransform.Span(0.86f, 1f, 0f, 14f);

            bool field = m.Phase != MomentPhase.Contact && m.Phase != MomentPhase.Result;
            if (field)
            {
                // marcador sobre o seu jogador (sempre dá para achar você em campo)
                var mk = UiKit.Node("VoceMarcador", WorldLayer());
                mk.anchorMin = mk.anchorMax = Vector2.zero;
                mk.pivot = new Vector2(0.5f, 0f);
                mk.sizeDelta = new Vector2(120f, 110f);
                var tag = UiKit.Image(mk, UiKit.RoundFlat, UiKit.Ink, "Etiqueta");
                tag.pixelsPerUnitMultiplier = 2.5f;
                tag.rectTransform.At(new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(120f, 52f));
                var tagIn = UiKit.Image(tag.transform, UiKit.RoundFlat, UiKit.Yellow, "Fundo");
                tagIn.pixelsPerUnitMultiplier = 2.5f;
                tagIn.rectTransform.Stretch(4f, 4f, 4f, 4f);
                UiKit.Text(tagIn.transform, "VOCÊ", 28, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold, false).rectTransform.Stretch(0f, 0f, 0f, 2f);
                var tri = UiKit.Image(mk, Icons.Get("tri"), UiKit.Yellow, "Seta");
                tri.rectTransform.At(new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(46f, 40f));
                tri.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
                _heroMarker = mk;

                // nome do drible (rapidinho, embaixo do placar)
                _trickText = UiKit.Title(root, "", 64, UiKit.Yellow);
                _trickText.rectTransform.Top(190f, 100f, 40f, 40f);
                _trickText.gameObject.SetActive(false);

                // setas na borda para companheiros fora da tela (opções de passe)
                m.Teammates(_mateData);
                foreach (var _ in _mateData)
                {
                    var a = UiKit.Image(WorldLayer(), Icons.Get("tri"), new Color(0.55f, 1f, 0.3f, 0.9f), "ForaDaTela");
                    var rt = a.rectTransform;
                    rt.anchorMin = rt.anchorMax = Vector2.zero;
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(54f, 46f);
                    _mateArrows.Add(rt);
                }
            }

            switch (m.Phase)
            {
                case MomentPhase.Intro:
                    if (!string.IsNullOrEmpty(m.IntroBanner))
                    {
                        var r = UiKit.Ribbon(root, m.IntroBanner, Btn.Green);
                        r.At(new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(820f, 130f));
                    }
                    break;
                case MomentPhase.Live:
                    if (m.TutorialActive && m.CarrierIsHero) Hint(root, "Toque na tela para agir antes");
                    break;
                case MomentPhase.Aiming:
                    BuildAimHud(root, m);
                    break;
                case MomentPhase.Contact:
                    BuildContactHud(root, m);
                    break;
                case MomentPhase.Result:
                    BuildResult(root, m);
                    break;
            }

            _toast = UiKit.Title(root, "", 120);
            _toast.rectTransform.At(new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(1060f, 220f));
            _toast.gameObject.SetActive(false);

            _flash = UiKit.Image(root, null, new Color(1f, 1f, 1f, 0f), "Flash");
            _flash.rectTransform.Stretch(-200f, -400f, -200f, -400f);
            _flash.raycastTarget = false;
        }

        static string Abbr(string team)
        {
            if (string.IsNullOrEmpty(team)) return "";
            var w = team.Split(' ');
            string t = w[0].Length >= 3 ? w[0] : team.Replace(" ", "");
            return t.Substring(0, Mathf.Min(3, t.Length)).ToUpperInvariant();
        }

        Text Hint(RectTransform root, string text)
        {
            var bg = UiKit.Image(root, UiKit.RoundFlat, new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.8f), "Dica");
            bg.pixelsPerUnitMultiplier = 2f;
            bg.rectTransform.Bottom(120f, 96f, 120f, 120f);
            var t = UiKit.Text(bg.transform, text, 38, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            t.rectTransform.Stretch(20f, 0f, 20f, 2f);
            FitText(t, 22);
            return t;
        }

        void BuildAimHud(RectTransform root, MomentController m)
        {
            _percent = UiKit.Title(WorldLayer(), "", 86);
            _percentRt = _percent.rectTransform;
            _percentRt.anchorMin = _percentRt.anchorMax = new Vector2(0f, 0f);
            _percentRt.pivot = new Vector2(0.5f, 0.5f);
            _percentRt.sizeDelta = new Vector2(320f, 130f);
            _percentZone = UiKit.Text(_percent.transform, "", 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            _percentZone.rectTransform.At(new Vector2(0.5f, 0f), new Vector2(0f, -10f), new Vector2(320f, 44f));

            string text = m.AwaitingIncoming
                ? (m.ContactKindNow == ContactKind.Cross ? "Cruzamento! Deslize para finalizar" : "Bola chegando! Deslize para finalizar")
                : m.Spec != null && m.Spec.SetPiece ? "Deslize para o gol: quanto mais longe, mais forte"
                : "Deslize: para o gol = chute, para um companheiro = passe";
            _hint = Hint(root, text);
        }

        // ======================= Cena da batida =======================

        void BuildContactHud(RectTransform root, MomentController m)
        {
            var layer = WorldLayer();
            // anel do tempo: fecha sobre a zona de batida; toque quando ele encostar na bola
            var ring = UiKit.Image(layer, UiKit.RingSprite, new Color(1f, 0.88f, 0.2f, 0.9f), "AnelTempo");
            _timingRing = ring.rectTransform;
            _timingRing.anchorMin = _timingRing.anchorMax = Vector2.zero;
            _timingRing.pivot = new Vector2(0.5f, 0.5f);
            var dot = UiKit.Image(layer, UiKit.Circle, new Color(1f, 1f, 1f, 0.25f), "Zona");
            _strikeDot = dot.rectTransform;
            _strikeDot.anchorMin = _strikeDot.anchorMax = Vector2.zero;
            _strikeDot.pivot = new Vector2(0.5f, 0.5f);
            _contactHint = Hint(root, "TOQUE NA BOLA!  ·  onde você toca = onde o pé bate");
            _feedback = UiKit.Title(root, "", 96, UiKit.Yellow);
            _feedback.rectTransform.At(new Vector2(0.5f, 0.74f), Vector2.zero, new Vector2(1000f, 160f));
        }

        void TickContact(MomentController m)
        {
            var cam = Camera.main;
            if (cam == null || _timingRing == null) return;
            var zone = ToLayer(cam, m.StrikeZoneWorld, out bool front);
            var edge = ToLayer(cam, m.StrikeZoneWorld + cam.transform.up * MomentController.BallVisualRadius, out _);
            float rad = Mathf.Max(36f, Vector2.Distance(zone, edge));
            _strikeDot.gameObject.SetActive(front);
            _strikeDot.anchoredPosition = zone;
            _strikeDot.sizeDelta = Vector2.one * rad * 2.3f;
            float t = m.ContactTimeToIdeal;
            float k = Mathf.Clamp01(t / 0.9f);
            _timingRing.gameObject.SetActive(front && t > -0.35f);
            _timingRing.anchoredPosition = zone;
            _timingRing.sizeDelta = Vector2.one * rad * 2f * (1.05f + k * 2.6f);
            var c = Mathf.Abs(t) < 0.08f ? new Color(0.45f, 1f, 0.4f, 1f) : new Color(1f, 0.88f, 0.2f, 0.9f);
            _timingRing.GetComponent<Image>().color = c;
        }

        void BuildResult(RectTransform root, MomentController m)
        {
            UiKit.Shade(root, true, 0.7f).rectTransform.Bottom(0f, 560f);
            // toque em qualquer lugar continua (o jogo também segue sozinho)
            var hit = UiKit.Image(root, null, new Color(0f, 0f, 0f, 0f), "ToqueContinua");
            hit.rectTransform.Stretch(-400f, -600f, -400f, -600f);
            hit.raycastTarget = true;
            hit.gameObject.AddComponent<Button>().onClick.AddListener(() => { Game.ContinueAfterMoment(); Refresh(); });

            var title = UiKit.Title(root, m.ResultLabel, 84, m.Outcome == MomentOutcome.Goal ? UiKit.Yellow : Color.white);
            title.rectTransform.Bottom(330f, 150f, 30f, 30f);
            FitText(title, 40);
            if (!string.IsNullOrEmpty(m.ContactFeedback) && m.ContactFeedback != "FUROU!")
                UiKit.Text(root, "Batida: " + m.ContactFeedback.ToLowerInvariant(), 34, UiKit.Muted).rectTransform.Bottom(290f, 50f);

            if (m.CanUndo)
            {
                var s = Game.Session;
                bool can = s.FreeUndosLeft > 0 || s.CanUseAdUndo;
                string label = s.FreeUndosLeft > 0 ? "VOLTAR LANCE · GRÁTIS" : s.CanUseAdUndo ? $"VOLTAR LANCE · ANÚNCIO ({s.AdUndosLeft})" : "SEM VOLTAS";
                var undo = UiKit.Button(root, label, Btn.Blue, Act(Game.RequestUndo), 36);
                undo.GetComponent<RectTransform>().Bottom(130f, 120f, 170f, 170f);
                undo.interactable = can;
                // contagem regressiva: o lance segue sozinho se você não voltar
                var bar = UiKit.Image(undo.transform, null, new Color(1f, 1f, 1f, 0.45f), "Tempo");
                _undoRing = bar.rectTransform;
                _undoRing.anchorMin = new Vector2(0f, 0f);
                _undoRing.anchorMax = new Vector2(1f, 0f);
                _undoRing.pivot = new Vector2(0f, 0f);
                _undoRing.sizeDelta = new Vector2(0f, 8f);
                _undoRing.anchoredPosition = new Vector2(0f, 14f);
            }
            UiKit.Text(root, m.Celebrating ? "toque para pular" : "toque para continuar", 30, UiKit.Muted).rectTransform.Bottom(60f, 50f);
        }

        void TickMoment()
        {
            var m = Game.Moment;
            if (_momentRoot == null) return;
            var cam = Camera.main;

            if (_trickText != null)
            {
                var tl = m.TrickLabel;
                _trickText.gameObject.SetActive(tl != null);
                if (tl != null) _trickText.text = L.T(tl);
            }

            if (_scoreText != null)
                _scoreText.text = $"{Game.Session.State.goalsFor} - {Game.Session.State.goalsAgainst}";

            if (m.Phase == MomentPhase.Contact) TickContact(m);

            if (_heroMarker != null && cam != null)
            {
                var pos = ToLayer(cam, m.Hero.transform.position + Vector3.up * 2.35f, out bool front);
                _heroMarker.gameObject.SetActive(front && m.Hero.gameObject.activeInHierarchy);
                _heroMarker.anchoredPosition = pos + Vector2.up * (6f * Mathf.Sin(Time.unscaledTime * 5f));
            }

            if (_mateArrows.Count > 0 && cam != null)
            {
                m.Teammates(_mateData);
                var size = _canvasRt.rect.size;
                var center = size * 0.5f;
                for (int i = 0; i < _mateArrows.Count; i++)
                {
                    var a = _mateArrows[i];
                    if (i >= _mateData.Count) { a.gameObject.SetActive(false); continue; }
                    var vp = cam.WorldToViewportPoint(_mateData[i].position + Vector3.up * 1f);
                    bool inside = vp.z > 0f && vp.x > 0.02f && vp.x < 0.98f && vp.y > 0.02f && vp.y < 0.9f;
                    // só quem está à frente ou nas laterais (opções de passe), nunca quem ficou para trás
                    bool useful = vp.z > 0f && vp.y > 0.12f;
                    a.gameObject.SetActive(!inside && useful && m.Phase != MomentPhase.Flight);
                    if (inside || !useful) continue;
                    var p = new Vector2(vp.x * size.x, vp.y * size.y);
                    if (vp.z < 0f) p = center - (p - center);
                    var dir = (p - center).normalized;
                    float sx = (size.x * 0.5f - 50f) / Mathf.Max(1e-3f, Mathf.Abs(dir.x));
                    float sy = (size.y * 0.5f - 200f) / Mathf.Max(1e-3f, Mathf.Abs(dir.y));
                    a.anchoredPosition = center + dir * Mathf.Min(sx, sy);
                    a.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
                }
            }

            // força ao lado da ponta da seta (projeção do 3D para a tela)
            if (_percent != null)
            {
                bool show = cam != null && m.AimVisible;
                if (show)
                {
                    var pos = ToLayer(cam, m.AimLabelWorld, out show);
                    var size = _canvasRt.rect.size;
                    pos.x = Mathf.Clamp(pos.x, 160f, size.x - 160f);
                    pos.y = Mathf.Clamp(pos.y, 300f, size.y - 300f);
                    _percentRt.anchoredPosition = pos;
                }
                _percent.gameObject.SetActive(show);
                _percent.text = m.AimPercent + "%";
                int z = m.PowerZone;
                bool invalid = m.CurrentAction == AimAction.Invalid;
                _percent.color = invalid ? new Color(0.75f, 0.75f, 0.75f) : z == 0 ? UiKit.Yellow : z < 0 ? Color.white : new Color(1f, 0.45f, 0.2f);
                _percentZone.text = invalid ? L.T("SEM ALVO") : L.T(m.CurrentAction == AimAction.Shot ? "CHUTE · " : "PASSE · ") + L.T(z == 0 ? "NA MEDIDA" : z < 0 ? "FRACO" : "FORTE DEMAIS");
                if (_hint != null) _hint.transform.parent.gameObject.SetActive(!m.Swiping);
            }

            if (_feedback != null)
            {
                string f = m.ContactFeedback;
                _feedback.gameObject.SetActive(f != null);
                if (f != null)
                {
                    _feedback.text = L.T(f);
                    _feedback.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(m.ContactFeedbackAge / 0.15f));
                }
                if (_contactHint != null) _contactHint.transform.parent.gameObject.SetActive(f == null);
            }

            if (_undoRing != null)
            {
                float left = Mathf.Clamp01(1f - m.ResultAge / PrototypeGame.UndoWindow);
                _undoRing.anchorMax = new Vector2(left, 0f);
            }

            // aviso grande ("GOOOL!") com efeito de pulo
            string toast = m.ToastText;
            if (_toast != null)
            {
                if (toast != _lastToast)
                {
                    _lastToast = toast;
                    _toastSince = Time.unscaledTime;
                }
                bool on = toast != null && m.Phase != MomentPhase.Intro && m.Phase != MomentPhase.Result;
                _toast.gameObject.SetActive(on);
                if (on)
                {
                    _toast.text = L.T(toast);
                    float k = Mathf.Clamp01((Time.unscaledTime - _toastSince) / 0.22f);
                    float scale = k < 1f ? Mathf.Lerp(0.4f, 1.15f, k) : 1f + 0.05f * Mathf.Sin((Time.unscaledTime - _toastSince) * 6f);
                    _toast.rectTransform.localScale = Vector3.one * scale;
                }
            }

            if (_flash != null) _flash.color = new Color(1f, 1f, 1f, m.FlashAlpha * 0.6f);
        }

        // ======================= Fim de jogo =======================

        void BuildPostMatch()
        {
            var r = Game.LastReport;
            var d = Game.LastDelta;
            var root = Screen0("FimDeJogo");
            if (r == null) return;
            UiKit.Backdrop(root);
            UiKit.Ribbon(root, "FIM DE JOGO").At(new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 140f));

            var sc = UiKit.Panel(root);
            ((RectTransform)sc.parent).Top(210f, 150f, 40f, 40f);
            var home = UiKit.Text(sc, r.home.ToUpperInvariant(), 38, Color.white, TextAnchor.MiddleRight);
            home.rectTransform.Span(0f, 0.37f, 20f, 10f);
            FitText(home, 22);
            var score = UiKit.Text(sc, $"{r.goalsFor} x {r.goalsAgainst}", 80, UiKit.Yellow, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            score.rectTransform.Span(0.37f, 0.63f);
            var away = UiKit.Text(sc, r.away.ToUpperInvariant(), 38, Color.white, TextAnchor.MiddleLeft);
            away.rectTransform.Span(0.63f, 1f, 10f, 20f);
            FitText(away, 22);

            // nota em destaque
            var ring = UiKit.Image(root, UiKit.Circle, new Color(1f, 1f, 1f, 0.95f), "Nota");
            ring.rectTransform.At(new Vector2(0.5f, 1f), new Vector2(0f, -380f), new Vector2(300f, 300f));
            var inner = UiKit.Image(ring.transform, UiKit.Circle, RatingColor(r.rating), "Cor");
            inner.rectTransform.Stretch(16f, 16f, 16f, 16f);
            var rt = UiKit.Text(inner.transform, F1(r.rating), 120, Color.white, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            rt.rectTransform.Stretch(0f, 0f, 0f, 20f);
            var lbl = UiKit.Text(inner.transform, "SUA NOTA", 28, Color.white, TextAnchor.LowerCenter, FontStyle.Bold);
            lbl.rectTransform.Stretch(0f, 0f, 0f, 46f);

            // estatísticas
            var stats = UiKit.Node("Estatisticas", root).Top(710f, 160f, 30f, 30f);
            string[] names = { "Gols", "Assist.", "Passes", "Chutes" };
            string[] vals = { r.heroGoals.ToString(), r.heroAssists.ToString(), r.passesCompleted.ToString(), $"{r.shotsOnTarget}/{r.shots}" };
            for (int i = 0; i < 4; i++)
            {
                var cell = UiKit.Node("Estat", stats);
                cell.Column(i, 4, 12f);
                UiKit.StatBox(cell, names[i], vals[i]);
            }

            // impacto na carreira
            var imp = UiKit.Panel(root);
            ((RectTransform)imp.parent).Top(910f, 420f, 40f, 40f);
            var head = UiKit.Text(imp, d != null ? "IMPACTO NA CARREIRA" : "PARTIDA AMISTOSA", 38, UiKit.Yellow, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            head.rectTransform.Top(16f, 60f, 30f, 30f);
            string body;
            if (d != null)
            {
                body = $"Moral  <b>{Signed(d.morale)}</b>\n" +
                       $"Confiança do técnico  <b>{Signed(d.coachTrust)}</b>\n" +
                       $"Valor de mercado  {Money(d.oldValue)} → <b>{Money(d.newValue)}</b>\n" +
                       $"Finalização  {d.oldFinishing} → <b>{d.newFinishing}</b>  (+{d.finishingXpGain} XP)\n" +
                       $"Passe  {d.oldPassing} → <b>{d.newPassing}</b>  (+{d.passingXpGain} XP)";
            }
            else body = "Partida rápida não altera a sua carreira.";
            var bt = UiKit.Text(imp, body, 36, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, false);
            bt.rectTransform.Stretch(30f, 90f, 30f, 20f);
            bt.lineSpacing = 1.25f;

            UiKit.Button(root, Game.IsCareerMatch ? "CONTINUAR" : "VOLTAR AO MENU", Btn.Yellow, Act(Game.LeavePostMatch), 60)
                .GetComponent<RectTransform>().Bottom(60f, 170f, 120f, 120f);
        }
    }

}
