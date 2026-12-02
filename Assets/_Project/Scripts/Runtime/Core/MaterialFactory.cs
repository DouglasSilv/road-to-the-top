using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RumoAoTopo.Core
{
    /// <summary>
    /// Cria e reaproveita materiais.
    /// Preferência: shaders próprios (Resources/RumoAoTopo/Shaders, incluídos no build por estarem em Resources).
    /// Reserva: materiais-base em Resources/RumoAoTopo (Standard/URP), criados pelo menu "Rumo ao Topo".
    /// </summary>
    public static class MaterialFactory
    {
        static Material _litBase, _unlitBase;
        static Shader _toon, _crowd, _transparent, _shadow, _outline;
        static bool _searched;
        static readonly Dictionary<Color32, Material> Lits = new Dictionary<Color32, Material>();
        static readonly Dictionary<Color32, Material> Unlits = new Dictionary<Color32, Material>();
        static readonly Dictionary<string, Material> Named = new Dictionary<string, Material>();

        static bool IsSrp => GraphicsSettings.currentRenderPipeline != null;

        static void FindShaders()
        {
            if (_searched) return;
            _searched = true;
            Look.EnsureApplied();
            _toon = Supported("RumoAoTopo/Toon");
            _crowd = Supported("RumoAoTopo/Crowd");
            _transparent = Supported("RumoAoTopo/UnlitTransparent");
            _shadow = Supported("RumoAoTopo/PlanarShadow");
            _outline = Supported("RumoAoTopo/Outline");
            if (_toon == null) Debug.LogWarning("[MaterialFactory] Shader RumoAoTopo/Toon indisponível; usando o padrão do Unity.");
        }

        static Shader Supported(string name)
        {
            var s = Shader.Find(name);
            return s != null && s.isSupported ? s : null;
        }

        static Material LitBase => _litBase != null
            ? _litBase
            : (_litBase = LoadBase("RumoAoTopo/Lit", IsSrp ? "Universal Render Pipeline/Lit" : "Standard"));

        static Material UnlitBase => _unlitBase != null
            ? _unlitBase
            : (_unlitBase = LoadBase("RumoAoTopo/Unlit", IsSrp ? "Universal Render Pipeline/Unlit" : "Unlit/Color"));

        static Material LoadBase(string resource, string shaderName)
        {
            var asset = Resources.Load<Material>(resource);
            if (asset != null) return asset;

            var shader = Shader.Find(shaderName);
            if (shader != null) return new Material(shader);

            Debug.LogWarning($"[MaterialFactory] Shader '{shaderName}' não encontrado; usando o material padrão.");
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var m = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
            Obj.Kill(tmp);
            return m;
        }

        static Material NewLit(Color c, Texture tex = null)
        {
            FindShaders();
            Material m;
            if (_toon != null) m = new Material(_toon);
            else
            {
                m = new Material(LitBase);
                Matte(m);
            }
            m.color = c;
            if (tex != null) m.mainTexture = tex;
            return m;
        }

        /// <summary>Cor sólida com a iluminação do jogo.</summary>
        public static Material Lit(Color c)
        {
            Color32 key = c;
            if (Lits.TryGetValue(key, out var m) && m != null) return m;
            m = NewLit(c);
            Lits[key] = m;
            return m;
        }

        /// <summary>Cor chapada, sem luz.</summary>
        public static Material Unlit(Color c)
        {
            Color32 key = c;
            if (Unlits.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(UnlitBase) { color = c };
            Unlits[key] = m;
            return m;
        }

        /// <summary>Material com textura procedural; a textura só é gerada na primeira vez.</summary>
        public static Material LitTextured(string key, Func<Texture2D> makeTexture, Vector2 tiling)
        {
            if (Named.TryGetValue(key, out var m) && m != null) return m;
            m = NewLit(Color.white, makeTexture());
            m.mainTextureScale = tiling;
            Named[key] = m;
            return m;
        }

        /// <summary>Material exclusivo (não compartilhado), ex.: atlas de um jogador.</summary>
        public static Material LitUnique(Texture2D tex) => NewLit(Color.white, tex);

        /// <summary>Malhas com cor por vértice (torcida, figurantes). uv2 controla o pulo.</summary>
        public static Material Crowd()
        {
            if (Named.TryGetValue("__crowd", out var m) && m != null) return m;
            FindShaders();
            if (_crowd != null) m = new Material(_crowd);
            else
            {
                var s = Shader.Find(IsSrp ? "Universal Render Pipeline/Particles/Unlit" : "Particles/Standard Unlit");
                m = s != null ? new Material(s) : new Material(LitBase);
            }
            Named["__crowd"] = m;
            return m;
        }

        /// <summary>Transparente exclusivo com uma textura existente (ex.: escudo com fundo transparente).</summary>
        public static Material TransparentUnique(Texture tex)
        {
            var m = new Material(Transparent("white", null)) { mainTexture = tex };
            return m;
        }

        /// <summary>Transparente sem luz, cor = textura x cor do vértice (seta, anéis, sombras, rede).</summary>
        public static Material Transparent(string key, Func<Texture2D> makeTexture)
        {
            key = "__tr_" + key;
            if (Named.TryGetValue(key, out var m) && m != null) return m;
            FindShaders();
            if (_transparent != null) m = new Material(_transparent);
            else
            {
                var s = Shader.Find(IsSrp ? "Universal Render Pipeline/Particles/Unlit" : "Sprites/Default");
                m = s != null ? new Material(s) : new Material(UnlitBase);
            }
            if (makeTexture != null) m.mainTexture = makeTexture();
            Named[key] = m;
            return m;
        }

        /// <summary>Sombra projetada no gramado (null se o aparelho não suportar o shader).</summary>
        public static Material PlanarShadow()
        {
            if (Named.TryGetValue("__shadow", out var m) && m != null) return m;
            FindShaders();
            if (_shadow == null) return null;
            m = new Material(_shadow);
            Named["__shadow"] = m;
            return m;
        }

        /// <summary>Contorno escuro de desenho animado (null se não suportado).</summary>
        public static Material Outline(float width = 5f)
        {
            string key = "__outline" + width;
            if (Named.TryGetValue(key, out var m) && m != null) return m;
            FindShaders();
            if (_outline == null) return null;
            m = new Material(_outline);
            m.SetFloat("_Width", width);
            Named[key] = m;
            return m;
        }

        /// <summary>Acrescenta o contorno como material extra (desenha a malha de novo).</summary>
        public static void AddOutline(Renderer r, float width = 5f)
        {
            var o = Outline(width);
            if (r == null || o == null) return;
            var mats = r.sharedMaterials;
            var list = new Material[mats.Length + 1];
            mats.CopyTo(list, 0);
            list[mats.Length] = o;
            r.sharedMaterials = list;
        }

        /// <summary>Faz os renderers projetarem sombra no gramado (desenha a malha de novo, achatada).</summary>
        public static void AddPlanarShadow(params Renderer[] renderers)
        {
            var sh = PlanarShadow();
            if (sh == null) return;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                var list = new Material[mats.Length + 1];
                mats.CopyTo(list, 0);
                list[mats.Length] = sh;
                r.sharedMaterials = list;
            }
        }

        static void Matte(Material m)
        {
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.12f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.12f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        }
    }
}
