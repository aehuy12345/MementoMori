using System;
using Shared.Data;

namespace Shared.Combat
{
    /// <summary>
    /// Chỉ số thử nghiệm của nhân vật, chưa cân bằng; chưa tính trang bị, skill và Soul Bonus. Chỉ dùng số nguyên, làm tròn xuống.
    /// Công thức không có trong Master, được đối chiếu với chỉ số thực của Illya và Amor.
    /// </summary>
    public static class CharacterStats
    {
        const long CoefficientScale = 1000000000;

        public static CombatStats Build(MasterData master, long characterId, int rarity, int level, int subLevel = 0)
        {
            var character = master.Characters[characterId];
            var potential = Array.Find(master.CharacterPotentials.Items,
                p => p.CharacterLevel == level && p.CharacterSubLevel == subLevel);
            var coefficient = Array.Find(master.CharacterPotentialCoefficients.Items,
                c => c.InitialRarityFlags == character.RarityFlags && c.RarityFlags == rarity).RarityCoefficientInfo;

            // Chưa làm tròn tổng trước khi chia, vì làm tròn sớm sẽ lệch kết quả 1 đơn vị.
            long total = potential.TotalBaseParameter * coefficient.MPerBillion + coefficient.B * CoefficientScale;
            long divisor = character.BaseParameterGrossCoefficient * CoefficientScale;
            var share = character.BaseParameterCoefficient;
            long str = total * share.Muscle / divisor;
            long dex = total * share.Energy / divisor;
            long mag = total * share.Intelligence / divisor;
            long sta = total * share.Health / divisor;

            long typeStat;
            switch (character.JobFlags)
            {
                case 1: typeStat = str; break;
                case 2: typeStat = dex; break;
                case 4: typeStat = mag; break;
                default: throw new InvalidOperationException($"JobFlags {character.JobFlags} không hợp lệ.");
            }

            var initial = character.InitialBattleParameter;
            return new CombatStats
            {
                Hp = sta * 10 + initial.HP,
                Atk = typeStat + initial.AttackPower,
                Spd = initial.Speed,
                Def = initial.Defense,
                PDef = str + initial.PhysicalDamageRelax,
                MDef = mag + initial.MagicDamageRelax,
                DefBreak = initial.DefensePenetration,
                PmDefBreak = initial.DamageEnhance,
                Acc = str / 2 + initial.Hit,
                Evd = dex / 2 + initial.Avoidance,
                Crit = dex / 2 + initial.Critical,
                CritRes = sta / 2 + initial.CriticalResist,
                CritDmgBoost = initial.CriticalDamageEnhance,
                PCritDmgCut = initial.PhysicalCriticalDamageRelax,
                MCritDmgCut = initial.MagicCriticalDamageRelax,
                // Hệ số mag / 2 là suy luận theo các chỉ số phụ khác, chưa đối chiếu với chỉ số thực.
                DebuffAcc = mag / 2 + initial.DebuffHit,
                DebuffRes = initial.DebuffResist,
                Str = str,
            };
        }
    }
}
