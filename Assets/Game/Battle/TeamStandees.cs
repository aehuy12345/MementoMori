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

        void Start()
        {
            ShowAlpha();
            Show(BetaPodiums, BotTeam.CharacterIds);
        }

        void ShowAlpha() => Show(AlphaPodiums, PlayerTeam.Ids);

        void Show(GameObject[] podiums, IReadOnlyList<int> ids)
        {
            for (var i = 0; i < podiums.Length; i++)
            {
                var filled = i < ids.Count;
                podiums[i].SetActive(filled);
                if (filled) podiums[i].GetComponentInChildren<SpriteRenderer>(true).sprite = SpriteFor(ids[i]);
            }
        }

        Sprite SpriteFor(int id)
        {
            foreach (var entry in Sprites)
                if (entry.Id == id) return entry.Sprite;
            return DefaultSprite;
        }
    }
}
