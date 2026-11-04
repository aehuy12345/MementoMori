namespace Shared.AI
{
    /// <summary>Ba hồ sơ AI nạp từ Assets/MasterData/AiProfiles. Game và Server tự đọc file rồi tạo class này.</summary>
    public sealed class AiProfileSet
    {
        public AiProfile Easy;
        public AiProfile Normal;
        public AiProfile Strong;
    }
}
