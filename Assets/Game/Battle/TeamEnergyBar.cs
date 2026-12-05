using UnityEngine;
using UnityEngine.UI;

namespace Game.BattleScene
{
    /// <summary>Thanh năng lượng của một đội: mỗi ô con là 1 năng lượng. Ô còn năng lượng giữ màu gốc, ô đã mất chuyển trắng.</summary>
    public sealed class TeamEnergyBar : MonoBehaviour
    {
        [Tooltip("Tắt: ô sáng từ trái sang (Alpha). Bật: ô sáng từ phải sang (Beta).")]
        public bool FillFromRight;
        public Color EmptyColor = Color.white;

        Image[] cells;
        Color fullColor;

        /// <summary>Sáng `energy` ô đầu (tính từ mép trái, hoặc mép phải nếu FillFromRight).</summary>
        public void SetEnergy(int energy)
        {
            if (cells == null)
            {
                // Mọi Image con trực tiếp, theo thứ tự trong Hierarchy. Màu ô đầu là màu "còn năng lượng".
                cells = new Image[transform.childCount];
                for (int i = 0; i < cells.Length; i++) cells[i] = transform.GetChild(i).GetComponent<Image>();
                fullColor = cells[0].color;
            }
            for (int i = 0; i < cells.Length; i++)
            {
                int slot = FillFromRight ? cells.Length - 1 - i : i;
                cells[i].color = slot < energy ? fullColor : EmptyColor;
            }
        }
    }
}
