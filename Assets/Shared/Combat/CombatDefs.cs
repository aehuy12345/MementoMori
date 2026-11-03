namespace Shared.Combat
{
    /// <summary>Giá trị khớp ElementType trong Master.</summary>
    public enum Element
    {
        Azure = 1,
        Crimson = 2,
        Emerald = 3,
        Amber = 4,
        Radiance = 5,
        Chaos = 6,
    }

    public enum DamageType
    {
        Physical,
        Magical,
        Direct,
    }

    public enum TargetKind
    {
        SingleEnemy,
        AllEnemies,
    }

    public sealed class CombatStats
    {
        public long Hp;
        public long Atk;
        public long Spd;
        public long Def;
        public long PDef;
        public long MDef;
        public long DefBreak;
        public long PmDefBreak;
        public long Acc;
        public long Evd;
        public long Crit;
        public long CritRes;
        public long CritDmgBoost;
        public long PCritDmgCut;
        public long MCritDmgCut;
    }

    public sealed class SkillDef
    {
        public int Id;
        public int Multiplier;
        public DamageType DamageType;
        public TargetKind Target;
        public int BaseCooldown;

        // -1 = dùng mặc định: CD = làm tròn lên (CD gốc / 2), giá theo ô skill (GamePlay.md mục 2, 3).
        public int CooldownOverride = -1;
        public int EnergyCostOverride = -1;

        public int Cooldown => CooldownOverride >= 0 ? CooldownOverride : (BaseCooldown + 1) / 2;
    }

    public sealed class UnitDef
    {
        public int CharacterId;
        public Element Element;
        public DamageType NormalAttackType;
        public CombatStats Stats;
        public SkillDef Skill1;
        public SkillDef Skill2;
    }
}
