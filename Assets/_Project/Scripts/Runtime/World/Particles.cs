using RumoAoTopo.Core;
using UnityEngine;

namespace RumoAoTopo.World
{
    /// <summary>Efeitos de partículas feitos por código (confete, fogos, faíscas de gol).</summary>
    public static class Particles
    {
        static Material Mat => MaterialFactory.Transparent("dot", ProceduralTextures.Dot);

        static ParticleSystem Make(string name, Vector3 pos, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        /// <summary>Chuva de papel picado nas cores do clube (cai devagar, girando).</summary>
        public static GameObject Confetti(Vector3 pos, Color a, Color b, Transform parent)
        {
            var ps = Make("Confete", pos, parent);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 6f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.gravityModifier = 0.08f;
            main.maxParticles = 600;
            main.startColor = new ParticleSystem.MinMaxGradient(Gradient(a, b, Color.white));
            var em = ps.emission;
            em.rateOverTime = 90f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(14f, 1f, 10f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 0.4f;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
            if (!Application.isPlaying) ps.Simulate(3f, true, true);
            return ps.gameObject;
        }

        /// <summary>Fogos de artifício: explosões coloridas que se repetem.</summary>
        public static GameObject Fireworks(Vector3 pos, Transform parent)
        {
            var ps = Make("Fogos", pos, parent);
            var main = ps.main;
            main.loop = true;
            main.duration = 1.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.gravityModifier = 0.6f;
            main.maxParticles = 400;
            main.startColor = new ParticleSystem.MinMaxGradient(Gradient(new Color(1f, 0.85f, 0.3f), new Color(0.4f, 0.9f, 1f), new Color(1f, 0.4f, 0.7f)));
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(Random.Range(0f, 0.6f), 120) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.3f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;
            ps.Play();
            if (!Application.isPlaying) ps.Simulate(0.5f, true, true);
            return ps.gameObject;
        }

        static Gradient Gradient(Color a, Color b, Color c)
        {
            var g = new Gradient { mode = GradientMode.Fixed };
            g.SetKeys(new[] { new GradientColorKey(a, 0.33f), new GradientColorKey(b, 0.66f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
    }
}
