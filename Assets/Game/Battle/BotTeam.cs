using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

namespace Game.BattleScene
{
    /// <summary>Preset bot lineup shown in the Beta team of CharacterSelectCanvas: one icon per slot, plus the team name.</summary>
    public sealed class BotTeam : MonoBehaviour
    {
        [Tooltip("Id nhân vật của bot, thứ tự = thứ tự ô trong BetaTeam.")]
        public int[] CharacterIds = { 14, 21, 22, 24, 26 };
        [Tooltip("5 Image BetaCharacter … BetaCharacter (4).")]
        public Image[] Slots;
        public TMP_Text TeamName;
        public string BotName = "BOT";

        readonly List<AsyncOperationHandle<Sprite>> handles = new List<AsyncOperationHandle<Sprite>>();
        Sprite[] icons = new Sprite[0];

        /// <summary>Icons (from IconWitch) in CharacterIds order; null until loaded.</summary>
        public IReadOnlyList<Sprite> Icons => icons;

        void Start()
        {
            TeamName.text = BotName;
            icons = new Sprite[CharacterIds.Length];
            for (var i = 0; i < Slots.Length && i < CharacterIds.Length; i++)
            {
                var image = Slots[i];
                var slot = i;
                var id = CharacterIds[i];
                var address = CharacterSelectList.IconAddress(id);
                var handle = Addressables.LoadAssetAsync<Sprite>(address);
                handles.Add(handle);
                handle.Completed += h =>
                {
                    if (h.Status != AsyncOperationStatus.Succeeded)
                    {
                        Debug.LogWarning($"Không nạp được icon {address} cho nhân vật {id}.", this);
                        return;
                    }
                    icons[slot] = h.Result;
                    image.sprite = h.Result;
                    image.color = Color.white; // the empty slot is tinted; show the icon in its own colors
                };
            }
        }

        void OnDestroy()
        {
            foreach (var handle in handles)
                if (handle.IsValid()) handle.Release();
        }
    }
}
