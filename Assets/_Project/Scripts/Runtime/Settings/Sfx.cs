using System.Collections.Generic;
using UnityEngine;

namespace RumoAoTopo
{
    public enum SfxId { Kick, Pass, Whistle, WhistleEnd, Net, Roar, Groan, Save, Post, Tackle, Whoosh, SlowMo, Miss, Click, Cheer }

    /// <summary>
    /// Sons do jogo gerados por código (sem arquivos de áudio, sem licença de terceiros): chute, apito, rede, torcida...
    /// Um ambiente de torcida em loop + alguns canais para efeitos. O volume geral segue a opção "Som".
    /// </summary>
    public static class Sfx
    {
        const int Rate = 22050;
        static readonly Dictionary<SfxId, AudioClip> Clips = new Dictionary<SfxId, AudioClip>();
        static AudioSource[] _voices;
        static AudioSource _crowd;
        static int _next;
        static System.Random _rnd = new System.Random(7);

        static void Ensure()
        {
            if (_voices != null && _voices[0] != null) return;
            var go = new GameObject("Som");
            if (Application.isPlaying) Object.DontDestroyOnLoad(go);
            _voices = new AudioSource[5];
            for (int i = 0; i < _voices.Length; i++)
            {
                _voices[i] = go.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
                _voices[i].spatialBlend = 0f;
            }
            _crowd = go.AddComponent<AudioSource>();
            _crowd.loop = true;
            _crowd.playOnAwake = false;
            _crowd.volume = 0f;
            _crowd.clip = Make("torcida", 4f, CrowdLoop);
        }

        public static void Play(SfxId id, float volume = 1f)
        {
            if (!Application.isPlaying || !GameSettings.Sound) return;
            Ensure();
            if (!Clips.TryGetValue(id, out var clip) || clip == null) Clips[id] = clip = Build(id);
            var v = _voices[_next++ % _voices.Length];
            v.pitch = id == SfxId.Click ? 1f : 0.94f + (float)_rnd.NextDouble() * 0.12f;
            v.PlayOneShot(clip, volume);
        }

        /// <summary>Murmúrio da torcida (0 = desliga). Usado na partida e nas cenas de estádio.</summary>
        public static void Crowd(float volume)
        {
            if (!Application.isPlaying) return;
            Ensure();
            _crowd.volume = volume * 0.35f;
            if (volume > 0f && !_crowd.isPlaying) _crowd.Play();
            if (volume <= 0f && _crowd.isPlaying) _crowd.Stop();
        }

        // ======================= síntese =======================

        delegate float Gen(float t, float dur);

        static AudioClip Make(string name, float dur, Gen g)
        {
            int n = Mathf.Max(1, (int)(dur * Rate));
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(g(i / (float)Rate, dur), -1f, 1f);
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        static float Noise() => (float)_rnd.NextDouble() * 2f - 1f;
        static float _lp, _lp2;

        static float LowNoise(float a)
        {
            _lp += (Noise() - _lp) * a;
            return _lp;
        }

        static float Env(float t, float attack, float decay) => t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);

        static AudioClip Build(SfxId id)
        {
            _lp = _lp2 = 0f;
            switch (id)
            {
                case SfxId.Kick:
                    return Make("chute", 0.25f, (t, d) =>
                        Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 45f, t / d) * t) * Env(t, 0.002f, 0.06f) * 0.9f
                        + Noise() * Env(t, 0.001f, 0.012f) * 0.6f);
                case SfxId.Pass:
                    return Make("passe", 0.18f, (t, d) =>
                        Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(150f, 70f, t / d) * t) * Env(t, 0.002f, 0.04f) * 0.55f
                        + Noise() * Env(t, 0.001f, 0.008f) * 0.35f);
                case SfxId.Whistle:
                case SfxId.WhistleEnd:
                {
                    float len = id == SfxId.Whistle ? 0.45f : 1.3f;
                    return Make("apito", len, (t, d) =>
                    {
                        float trill = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 32f * t);
                        float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((d - t) / 0.06f);
                        if (id == SfxId.WhistleEnd) env *= t < 0.35f ? 1f : t < 0.45f ? 0f : 1f; // dois toques
                        return (Mathf.Sin(2f * Mathf.PI * 2950f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 3010f * t) * 0.3f) * trill * env * 0.45f;
                    });
                }
                case SfxId.Net:
                    return Make("rede", 0.5f, (t, d) => (Noise() - LowNoise(0.3f)) * Env(t, 0.01f, 0.12f) * 0.5f);
                case SfxId.Roar:
                case SfxId.Cheer:
                {
                    float len = id == SfxId.Roar ? 3.2f : 1.8f;
                    return Make("grito", len, (t, d) =>
                    {
                        float env = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((d - t) / 1.2f);
                        _lp2 += (LowNoise(0.25f) - _lp2) * 0.5f;
                        return _lp2 * env * 2.6f * (0.85f + 0.15f * Mathf.Sin(t * 9f));
                    });
                }
                case SfxId.Groan:
                    return Make("lamento", 1.4f, (t, d) =>
                        LowNoise(0.08f) * Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((d - t) / 0.7f) * 3.5f);
                case SfxId.Save:
                    return Make("defesa", 0.3f, (t, d) =>
                        Mathf.Sin(2f * Mathf.PI * 80f * t) * Env(t, 0.003f, 0.07f) * 0.7f + LowNoise(0.4f) * Env(t, 0.002f, 0.05f) * 0.8f);
                case SfxId.Post:
                    return Make("trave", 1.1f, (t, d) =>
                        (Mathf.Sin(2f * Mathf.PI * 1180f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 2730f * t) * 0.3f
                         + Mathf.Sin(2f * Mathf.PI * 4210f * t) * 0.2f) * Env(t, 0.001f, 0.25f) * 0.5f);
                case SfxId.Tackle:
                    return Make("carrinho", 0.35f, (t, d) =>
                        Mathf.Sin(2f * Mathf.PI * 60f * t) * Env(t, 0.004f, 0.08f) * 0.7f + LowNoise(0.5f) * Env(t, 0.004f, 0.12f));
                case SfxId.Whoosh:
                case SfxId.Miss:
                case SfxId.SlowMo:
                {
                    float len = id == SfxId.SlowMo ? 0.7f : 0.4f;
                    return Make("vento", len, (t, d) =>
                    {
                        float k = t / d;
                        float a = id == SfxId.SlowMo ? Mathf.Lerp(0.5f, 0.05f, k) : Mathf.Lerp(0.08f, 0.5f, k);
                        return LowNoise(a) * Mathf.Sin(Mathf.PI * k) * 1.6f;
                    });
                }
                default: // clique de interface
                    return Make("clique", 0.04f, (t, d) => Mathf.Sin(2f * Mathf.PI * 1400f * t) * Env(t, 0.001f, 0.008f) * 0.4f);
            }
        }

        static float CrowdLoop(float t, float d)
        {
            // murmúrio contínuo com "ondas" lentas; as pontas se cruzam para o loop não estalar
            float body = LowNoise(0.12f) * (0.8f + 0.2f * Mathf.Sin(t * 1.3f) * Mathf.Sin(t * 0.7f));
            float edge = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((d - t) / 0.2f);
            return body * 2.2f * Mathf.Lerp(0.6f, 1f, edge);
        }
    }
}
