using System;

namespace Shared.Combat
{
    public readonly struct HitResult
    {
        public readonly bool Hit;
        public readonly bool Crit;
        public readonly long Damage;

        public HitResult(bool hit, bool crit, long damage)
        {
            Hit = hit;
            Crit = crit;
            Damage = damage;
        }
    }

    /// <summary>
    /// Sát thương của một đòn theo TinhSatThuong.md mục 3–5. Chỉ dùng số nguyên, mỗi bước làm tròn xuống.
    /// Shield của bước 6 nằm ở Battle. Phần còn lại của bước 6 (Damage Dealing/Taken, Cut...) chưa có.
    /// </summary>
    public static class DamageCalculator
    {
        const int Full = 10000;

        // Vòng Azure → Crimson → Emerald → Amber → Azure; Radiance và Chaos khắc lẫn nhau.
        public static bool HasAdvantage(Element attacker, Element defender)
        {
            switch (attacker)
            {
                case Element.Azure: return defender == Element.Crimson;
                case Element.Crimson: return defender == Element.Emerald;
                case Element.Emerald: return defender == Element.Amber;
                case Element.Amber: return defender == Element.Azure;
                case Element.Radiance: return defender == Element.Chaos;
                case Element.Chaos: return defender == Element.Radiance;
                default: return false;
            }
        }

        public static int HitChance(CombatStats attacker, CombatStats defender, bool advantage, CombatBalance b)
        {
            long chance = Full - MulDiv(b.KEvdMax, defender.Evd, defender.Evd + attacker.Acc);
            if (advantage)
                chance += b.KElemHit;
            return Clamp(chance);
        }

        public static int CritChance(CombatStats attacker, CombatStats defender, bool advantage, CombatBalance b)
        {
            long chance = MulDiv(b.KCritMax, attacker.Crit, attacker.Crit + defender.CritRes);
            if (advantage)
                chance += b.KElemCrit;
            return Clamp(chance);
        }

        /// <summary>Tỉ lệ gắn debuff, TinhSatThuong.md mục 4. Rate là tỉ lệ ghi trên skill.</summary>
        public static int DebuffChance(CombatStats attacker, CombatStats defender, int rate, CombatBalance b)
        {
            long difference = MulDiv(b.KDebuffMax, attacker.DebuffAcc - defender.DebuffRes, attacker.DebuffAcc + defender.DebuffRes);
            return Clamp(MulDiv(rate, Full + difference, Full));
        }

        /// <summary>Bước 1–5: sát thương trước khi dao động.</summary>
        public static long BeforeVariance(CombatStats attacker, CombatStats defender, int multiplier, DamageType type, bool crit, bool advantage, CombatBalance b)
        {
            long damage = MulDiv(attacker.Atk, multiplier, Full);

            if (type != DamageType.Direct)
            {
                long scaledAtk = MulDiv(b.KDef, attacker.Atk, Full);
                long def = Math.Max(0, defender.Def - attacker.DefBreak);
                long typeDef = Math.Max(0, (type == DamageType.Physical ? defender.PDef : defender.MDef) - attacker.PmDefBreak);
                damage = MulDiv(damage, scaledAtk, def + scaledAtk);
                damage = MulDiv(damage, scaledAtk, typeDef + scaledAtk);

                if (crit)
                {
                    long cut = type == DamageType.Physical ? defender.PCritDmgCut : defender.MCritDmgCut;
                    damage = MulDiv(damage, Math.Max(Full, b.KCritDmg + attacker.CritDmgBoost - cut), Full);
                }
            }

            return advantage ? MulDiv(damage, b.KElemDmg, Full) : damage;
        }

        /// <summary>Thứ tự rút RNG cố định: trúng → crit → dao động. Trượt thì dừng, Direct không rút crit, chắc trúng không rút trúng.</summary>
        public static HitResult Roll(CombatStats attacker, CombatStats defender, Element attackerElement, Element defenderElement, int multiplier, DamageType type, CombatBalance b, SeededRng rng, bool guaranteedHit = false)
        {
            bool advantage = HasAdvantage(attackerElement, defenderElement);

            if (!guaranteedHit && rng.NextInt(Full) >= HitChance(attacker, defender, advantage, b))
                return new HitResult(false, false, 0);

            bool crit = type != DamageType.Direct && rng.NextInt(Full) < CritChance(attacker, defender, advantage, b);
            long damage = BeforeVariance(attacker, defender, multiplier, type, crit, advantage, b);
            int variance = Full - b.KDmgVar + rng.NextInt(2 * b.KDmgVar + 1);
            return new HitResult(true, crit, Math.Max(1, MulDiv(damage, variance, Full)));
        }

        // checked: tràn số phải báo lỗi ngay, không được âm thầm ra kết quả sai.
        static long MulDiv(long a, long b, long c)
        {
            return c == 0 ? 0 : checked(a * b) / c;
        }

        static int Clamp(long chance)
        {
            return (int)Math.Max(0, Math.Min(Full, chance));
        }
    }
}
