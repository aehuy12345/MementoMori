using System.Collections.Generic;
using Shared.Combat;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

namespace Game.BattleScene
{
    /// <summary>Fills the character list of CharacterSelectCanvas with one CharacterSlot per sample character (NhanVatMau.md).</summary>
    public sealed class CharacterSelectList : MonoBehaviour
    {
        // Address of the Addressable folder Assets/Assets/IconWitch; each icon is IconWitch/CHR_000021_00_s.png.
        const string IconFolder = "IconWitch";

        [Tooltip("Content của Scroll View danh sách nhân vật.")]
        public Transform Content;
        public GameObject SlotPrefab;

        readonly List<AsyncOperationHandle<Sprite>> handles = new List<AsyncOperationHandle<Sprite>>();

        public static string IconAddress(int id) => $"{IconFolder}/CHR_{id:D6}_00_s.png";

        void Start()
        {
            foreach (var id in SampleUnits.CharacterIds)
            {
                var slot = Instantiate(SlotPrefab, Content);
                slot.name = $"CharacterSlot {id}";
                var image = slot.GetComponentInChildren<Image>();
                var address = IconAddress(id);
                var handle = Addressables.LoadAssetAsync<Sprite>(address);
                handles.Add(handle);
                handle.Completed += h =>
                {
                    if (h.Status == AsyncOperationStatus.Succeeded) image.sprite = h.Result;
                    else Debug.LogWarning($"Không nạp được icon {address} cho nhân vật {id}.", this);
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
