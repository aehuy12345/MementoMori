using UnityEngine;
using UnityEngine.UI;

namespace Game.BattleScene
{
    /// <summary>Thanh năng lượng dọc của một đội: mỗi ô con là 1 năng lượng, ô con đầu tiên nằm trên cùng.
    /// Ô sáng tính từ dưới lên, nên năng lượng tụt từ trên xuống. Ô còn năng lượng giữ màu gốc, ô đã mất chuyển trắng.
    /// ShowCost cho các ô sẽ bị trừ nhấp nháy; hết năng lượng thì mọi ô nhấp nháy viền đỏ.</summary>
    public sealed class TeamEnergyBar : MonoBehaviour
    {
        public Color EmptyColor = Color.white;
        [Tooltip("Màu viền nhấp nháy khi hết năng lượng.")]
        public Color NoEnergyOutline = Color.red;
        [Tooltip("Số lần nhấp nháy mỗi giây.")]
        [Min(.1f)] public float BlinkRate = 2;

        Image[] cells;
        Outline[] outlines;
        Color fullColor;
        int energy;
        int cost;      // last `cost` lit cells blink
        bool noEnergy; // every cell blinks a red outline

        /// <summary>Sáng `energy` ô tính từ dưới lên.</summary>
        public void SetEnergy(int energy)
        {
            Cache();
            this.energy = energy;
            Paint(true);
        }

        /// <summary>Nhấp nháy `cost` ô sáng ngoài cùng (phần sẽ bị trừ). Năng lượng đang là 0 thì mọi ô nhấp nháy viền đỏ.</summary>
        public void ShowCost(int cost)
        {
            Cache();
            noEnergy = energy == 0;
            this.cost = Mathf.Min(cost, energy);
            Paint(true);
        }

        public void HideCost()
        {
            Cache();
            cost = 0;
            noEnergy = false;
            Paint(true);
        }

        void Update()
        {
            if (cost > 0 || noEnergy) Paint(Mathf.Repeat(Time.unscaledTime * BlinkRate, 1) < .5f);
        }

        void Cache()
        {
            if (cells != null) return;
            // Mọi Image con trực tiếp, theo thứ tự trong Hierarchy. Màu ô đầu là màu "còn năng lượng".
            cells = new Image[transform.childCount];
            outlines = new Outline[cells.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = transform.GetChild(i).GetComponent<Image>();
                outlines[i] = cells[i].gameObject.AddComponent<Outline>();
                outlines[i].effectColor = NoEnergyOutline;
                outlines[i].effectDistance = new Vector2(4, -4);
                outlines[i].enabled = false;
            }
            fullColor = cells[0].color;
        }

        // on = the "lit" half of the blink.
        void Paint(bool on)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                int slot = cells.Length - 1 - i; // slot 0 = bottom cell (last child)
                bool lit = slot < energy && !(slot >= energy - cost && !on);
                cells[i].color = lit ? fullColor : EmptyColor;
                outlines[i].enabled = noEnergy && on;
            }
        }
    }
}
