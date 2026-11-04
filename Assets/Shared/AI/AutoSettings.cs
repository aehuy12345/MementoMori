namespace Shared.AI
{
    public enum TargetPreference
    {
        None,
        LowestHp,
        Healer,
        Random,
    }

    /// <summary>Tùy chỉnh Auto của một nhân vật (AI_Combat.md mục 8).</summary>
    public sealed class AutoSettings
    {
        public static readonly AutoSettings Default = new AutoSettings();

        public bool UseSkill1 = true;
        public bool UseSkill2 = true;
        public TargetPreference Target = TargetPreference.None;

        /// <summary>Bật: AI cân nhắc để dành năng lượng. Tắt: có skill dùng được là dùng ngay.</summary>
        public bool ManageEnergy = true;
    }
}
