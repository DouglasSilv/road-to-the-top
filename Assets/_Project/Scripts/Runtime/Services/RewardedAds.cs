using System;
using UnityEngine;

namespace RumoAoTopo.Services
{
    /// <summary>
    /// Interface de anúncio recompensado. Na Fase 1 a implementação real usa AdMob;
    /// o jogo só conhece esta interface (fácil de testar e de trocar de rede).
    /// </summary>
    public interface IRewardedAdService
    {
        bool IsReady { get; }
        void Show(string placement, Action<bool> onFinished);
    }

    /// <summary>Simulação: tela escura com contagem de 3 s. Fechar antes = sem recompensa.</summary>
    public sealed class FakeRewardedAdService : MonoBehaviour, IRewardedAdService
    {
        public const float Duration = 3f;

        Action<bool> _callback;

        public bool IsReady => !Showing;
        public bool Showing { get; private set; }
        public float Remaining { get; private set; }

        public void Show(string placement, Action<bool> onFinished)
        {
            if (Showing) return;
            Debug.Log($"[Ads] Anúncio recompensado simulado: {placement}");
            Showing = true;
            Remaining = Duration;
            _callback = onFinished;
        }

        public void Cancel() => Complete(false);

        void Update()
        {
            if (!Showing) return;
            Remaining -= Time.unscaledDeltaTime;
            if (Remaining <= 0f) Complete(true);
        }

        void Complete(bool rewarded)
        {
            if (!Showing) return;
            Showing = false;
            var cb = _callback;
            _callback = null;
            cb?.Invoke(rewarded);
        }
    }
}
