using System;

namespace Shared.AI
{
    /// <summary>
    /// Bộ trọng số của AI chấm điểm (AI_Combat.md mục 4, 6). Chỉ dùng số nguyên để tính điểm tất định.
    /// Đặc trưng tính theo phần vạn, nên điểm = phần vạn × trọng số. Đây là số tay, sẽ được train lại.
    /// </summary>
    [Serializable]
    public sealed class AiProfile
    {
        public int Damage = 10;         // Theo phần vạn HP tối đa của mục tiêu. Tính cả Bleed
        public int Heal = 12;           // Theo phần vạn HP tối đa của người nhận. Mất máu do SelfDamage bị trừ cùng trọng số
        public int Shield = 8;          // Theo phần vạn HP tối đa của người nhận
        public int Buff = 1;            // Theo phần vạn giá trị ghi trên hiệu ứng × số lượt
        public int Debuff = 1;          // Như Buff, nhân thêm tỉ lệ gắn
        public int Fainted = 3;         // Theo tỉ lệ gắn × số lượt
        public int Dispel = 1;          // Theo tỉ lệ xua thành công
        public int EnergyCost = 500;    // Trừ cho mỗi năng lượng tiêu, cộng cho mỗi năng lượng đánh thường mang lại
        public int TargetPreference = 5000; // Cộng cho mục tiêu khớp tùy chỉnh Auto
        public int Noise;               // Cộng thêm số ngẫu nhiên trong [0, Noise) vào điểm

        public static readonly AiProfile Easy = new AiProfile { Noise = 300000 };
        public static readonly AiProfile Normal = new AiProfile { Noise = 100000 };
        public static readonly AiProfile Strong = new AiProfile();
    }
}
