using System;
using UnityEngine;

namespace RumoAoTopo.Data
{
    /// <summary>
    /// Descrição de um momento-chave (dados puros). Posições em metros: x = largura, y = profundidade (eixo Z do mundo).
    /// Na Fase 1 estes specs serão gerados pelo MomentDirector a partir da posição do jogador,
    /// força dos times e placar; no protótipo vêm de um JSON fixo.
    /// </summary>
    [Serializable]
    public sealed class MomentSpec
    {
        public string id;
        public string title;
        public string description;
        public int minute;
        public bool penalty;
        /// <summary>Falta direta: barreira na frente, bola parada (o jogador corre para a bola).</summary>
        public bool freeKick;
        public bool SetPiece => penalty || freeKick;
        public bool bigChance;
        public Vector2 hero;
        public Vector2[] teammates = new Vector2[0];
        public Vector2[] defenders = new Vector2[0];
        public float keeperSkill = 0.5f;
        public float defenderSkill = 0.5f;

        public static Vector3 ToWorld(Vector2 p) => new Vector3(p.x, 0f, p.y);

        public MomentSpec Clone()
        {
            var c = (MomentSpec)MemberwiseClone();
            c.teammates = (Vector2[])(teammates ?? new Vector2[0]).Clone();
            c.defenders = (Vector2[])(defenders ?? new Vector2[0]).Clone();
            return c;
        }
    }

    [Serializable]
    public sealed class MomentSpecList
    {
        public MomentSpec[] moments;
    }

    public static class MomentLibrary
    {
        public const string PrototypePath = "RumoAoTopo/Data/prototype_moments";

        public static MomentSpec[] LoadPrototype()
        {
            var ta = Resources.Load<TextAsset>(PrototypePath);
            if (ta == null)
            {
                Debug.LogError($"[MomentLibrary] Arquivo Resources/{PrototypePath}.json não encontrado.");
                return new MomentSpec[0];
            }
            var list = JsonUtility.FromJson<MomentSpecList>(ta.text);
            return list?.moments ?? new MomentSpec[0];
        }
    }
}
