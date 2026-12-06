using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.BattleScene
{
    /// <summary>Puts each team's characters on the podium standees: team slot i = podium i. Podiums without a character are hidden.</summary>
    public sealed class TeamStandees : MonoBehaviour
    {
        [Serializable]
        public struct CharacterSprite
        {
            public int Id;
            public Sprite Sprite;
        }

        [Tooltip("Ảnh dùng cho nhân vật chưa có ảnh riêng trong Sprites.")]
        public Sprite DefaultSprite;
        [Tooltip("Ảnh riêng theo id nhân vật. Có ảnh mới thì thêm một dòng.")]
        public CharacterSprite[] Sprites;
        public PlayerTeam PlayerTeam;
        public BotTeam BotTeam;
        [Tooltip("5 KhungWatercolor trong Map → CompBattle → Alpha, theo thứ tự ô đội hình.")]
        public GameObject[] AlphaPodiums;
        [Tooltip("5 KhungWatercolor trong Map → CompBattle → Beta, theo thứ tự ô đội hình.")]
        public GameObject[] BetaPodiums;

        void Awake() => PlayerTeam.Changed += ShowAlpha;

        void Start() => Refresh();

        /// <summary>Shows both teams again, every standee in its own colors (used when a battle starts).</summary>
        public void Refresh()
        {
            ShowAlpha();
            Show(BetaPodiums, BotTeam.CharacterIds);
        }

        /// <summary>A dead character's standee turns gray.</summary>
        public void SetDead(bool alpha, int slot) =>
            Standee(alpha ? AlphaPodiums : BetaPodiums, slot).color = DeadColor;

        static readonly Color DeadColor = new Color(0.35f, 0.35f, 0.35f);

        /// <summary>Sprite of the character in a team slot (used by the witch standee).</summary>
        public Sprite SpriteOf(bool alpha, int slot) =>
            SpriteFor(alpha ? PlayerTeam.Ids[slot] : BotTeam.CharacterIds[slot]);

        void ShowAlpha() => Show(AlphaPodiums, PlayerTeam.Ids);

        void Show(GameObject[] podiums, IReadOnlyList<int> ids)
        {
            for (var i = 0; i < podiums.Length; i++)
            {
                var filled = i < ids.Count;
                podiums[i].SetActive(filled);
                if (!filled) continue;
                var standee = Standee(podiums, i);
                standee.sprite = SpriteFor(ids[i]);
                standee.color = Color.white;
            }
        }

        static SpriteRenderer Standee(GameObject[] podiums, int slot) => podiums[slot].GetComponentInChildren<SpriteRenderer>(true);

        Sprite SpriteFor(int id)
        {
            foreach (var entry in Sprites)
                if (entry.Id == id) return entry.Sprite;
            return DefaultSprite;
        }
    }
}
