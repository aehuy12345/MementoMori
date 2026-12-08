using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.BattleScene
{
    /// <summary>The player's lineup in AlphaTeam of CharacterSelectCanvas: characters fill the slots from the left; clicking a slot removes its character and shifts the ones to its right left.</summary>
    public sealed class PlayerTeam : MonoBehaviour
    {
        [Tooltip("5 Image AlphaCharacter … AlphaCharacter (4), mỗi ô có Button.")]
        public Image[] Slots;

        /// <summary>Raised whenever a character is added or removed.</summary>
        public event Action Changed;

        readonly List<int> ids = new List<int>();
        readonly List<Sprite> icons = new List<Sprite>();
        Sprite emptySprite;
        Color emptyColor;

        void Awake()
        {
            emptySprite = Slots[0].sprite;
            emptyColor = Slots[0].color;
            for (var i = 0; i < Slots.Length; i++)
            {
                var index = i;
                Slots[i].GetComponent<Button>().onClick.AddListener(() => RemoveAt(index));
            }
        }

        public bool Contains(int id) => ids.Contains(id);

        /// <summary>Character ids in slot order.</summary>
        public IReadOnlyList<int> Ids => ids;

        /// <summary>Icons (from IconWitch) in slot order, same order as Ids.</summary>
        public IReadOnlyList<Sprite> Icons => icons;

        /// <summary>Puts the character in the first empty slot; does nothing when the team is full.</summary>
        public void Add(int id, Sprite icon)
        {
            if (ids.Count >= Slots.Length) return;
            ids.Add(id);
            icons.Add(icon);
            Refresh();
        }

        public void Remove(int id) => RemoveAt(ids.IndexOf(id));

        void RemoveAt(int index)
        {
            if (index < 0 || index >= ids.Count) return; // empty slot
            ids.RemoveAt(index);
            icons.RemoveAt(index);
            Refresh();
        }

        void Refresh()
        {
            for (var i = 0; i < Slots.Length; i++)
            {
                var filled = i < ids.Count;
                Slots[i].sprite = filled ? icons[i] : emptySprite;
                Slots[i].color = filled ? Color.white : emptyColor; // the empty slot is tinted; show the icon in its own colors
            }
            Changed?.Invoke();
        }
    }
}
