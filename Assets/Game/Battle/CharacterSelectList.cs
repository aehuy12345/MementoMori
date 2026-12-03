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
        [Tooltip("PlayerTeam trên AlphaInfo: bấm ô trong danh sách để thêm vào / gỡ khỏi đội.")]
        public PlayerTeam Team;
        [Tooltip("Màu icon của nhân vật đã có trong đội.")]
        public Color SelectedColor = Color.gray;

        readonly List<AsyncOperationHandle<Sprite>> handles = new List<AsyncOperationHandle<Sprite>>();
        readonly Dictionary<int, Image> images = new Dictionary<int, Image>();

        public static string IconAddress(int id) => $"{IconFolder}/CHR_{id:D6}_00_s.png";

        void Start()
        {
            Team.Changed += RefreshSelected;
            foreach (var id in SampleUnits.CharacterIds)
            {
                var slot = Instantiate(SlotPrefab, Content);
                slot.name = $"CharacterSlot {id}";
                var image = slot.GetComponentInChildren<Image>();
                images[id] = image;
                slot.GetComponent<Button>().onClick.AddListener(() =>
                {
                    if (Team.Contains(id)) Team.Remove(id);
                    else Team.Add(id, image.sprite);
                });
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

        void RefreshSelected()
        {
            foreach (var pair in images)
                pair.Value.color = Team.Contains(pair.Key) ? SelectedColor : Color.white;
        }

        void OnDestroy()
        {
            Team.Changed -= RefreshSelected;
            foreach (var handle in handles)
                if (handle.IsValid()) handle.Release();
        }
    }
}
