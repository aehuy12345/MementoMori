namespace Shared.Combat
{
    /// <summary>
    /// Hằng số cân bằng (GamePlay.md, TinhSatThuong.md mục 6). Tỉ lệ dùng đơn vị 1/100%: 10000 = 100%.
    /// Giá trị mặc định là điểm xuất phát; phía gọi sẽ nạp từ file cân bằng rồi truyền vào.
    /// </summary>
    public sealed class CombatBalance
    {
        public int KDef = 30000;
        public int KCritDmg = 15000;
        public int KCritMax = 6000;
        public int KEvdMax = 3000;
        public int KElemDmg = 12500;
        public int KElemCrit = 1000;
        public int KElemHit = 1000;
        public int KDmgVar = 500;
        public int KDebuffMax = 3000;

        public int EnergyMax = 10;
        public int EnergyStart = 3;
        public int EnergyPerTurn = 2;
        public int EnergyPerNormalAttack = 1;
        public int Skill1Cost = 2;
        public int Skill2Cost = 3;

        // G1 trong design/flows/README.md. Luật khi hết TURN ở PvP real-time chưa chốt.
        public int MaxTurns = 30;
    }
}
