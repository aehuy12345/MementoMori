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
        NoEnemy,    // Skill không đánh địch, chỉ có hiệu ứng.
        RandomEnemies,      // TargetCount địch ngẫu nhiên, không trùng nhau
        HighestHpEnemies,   // TargetCount địch có HP hiện tại cao nhất
        FrontAndAdjacent,   // Địch đối diện và các ô kề
        FrontEnemy,         // Chỉ địch đối diện
        LowestHpEnemies,    // TargetCount địch có HP hiện tại thấp nhất
        HighestHpRateEnemies, // TargetCount địch có tỉ lệ HP còn lại cao nhất
        HighestSpdEnemies,  // TargetCount địch có SPD trong trận cao nhất
    }

    public enum EffectKind
    {
        Heal,           // Value = % ATK người dùng
        Fainted,        // Mất pha hành động trong Turns lượt
        Bleed,          // Value = % ATK người gắn, trừ máu đầu mỗi pha hành động của người mang
        Shield,         // Value = % tổng sát thương của skill. Turns = 0: tồn tại tới khi cạn hoặc bị xua
        Stat,           // Value > 0 là buff, Value < 0 là debuff, cách tính theo Scale
        DispelDebuff,   // Xua 1 debuff
        DispelBuff,     // Xua 1 buff, xét Debuff ACC/RES như gắn debuff
        SelfDamage,     // Value = % HP hiện tại của người dùng
    }

    public enum EffectTarget
    {
        SkillTargets,   // Mục tiêu của skill. Hiệu ứng sau đòn đánh chỉ áp cho mục tiêu trúng đòn
        Self,
        AllAllies,
        LowestHpAlly,
        HighestAtkAlly,
        RandomAllies,   // Số lượng theo Count
        PreviousEffect, // Đúng các mục tiêu của hiệu ứng liền trước
    }

    public enum StatKind
    {
        Atk,
        Def,
        Spd,
    }

    public enum StatScale
    {
        TargetBase,     // Value% chỉ số gốc của người nhận
        CasterAtk,      // Value% ATK trong trận của người dùng
        TargetBaseByHp, // Value% × tỉ lệ HP còn lại × chỉ số gốc của người nhận
    }

    public enum EffectCondition
    {
        None,
        TargetAtkHigher,    // ATK mục tiêu cao hơn người dùng
        TargetStrLower,     // STR mục tiêu thấp hơn người dùng
    }

    public sealed class EffectDef
    {
        public EffectKind Kind;
        public EffectTarget Target;
        public int Value;
        public int Turns;
        public int Count;
        public StatKind Stat;
        public StatScale Scale;
        public EffectCondition Condition;
        public bool BeforeAttack;

        // Chỉ dùng cho debuff và DispelBuff: tỉ lệ ghi trên skill.
        public int Chance = 10000;

        // Dùng chung lần gieo với hiệu ứng liền trước, ví dụ 50% gắn cả Fainted lẫn Bleed.
        public bool SharePreviousRoll;

        public bool IsDebuff => Kind == EffectKind.Fainted || Kind == EffectKind.Bleed || (Kind == EffectKind.Stat && Value < 0);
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
        public long DebuffAcc;
        public long DebuffRes;
        public long Str;

        public CombatStats Clone()
        {
            return (CombatStats)MemberwiseClone();
        }
    }

    public sealed class SkillDef
    {
        public int Id;
        public int Multiplier;
        public DamageType DamageType;
        public TargetKind Target;
        public int TargetCount = 1;
        public int Hits = 1;
        public int BaseCooldown;

        // -1 = dùng mặc định: CD = làm tròn lên (CD gốc / 2), giá theo ô skill (GamePlay.md mục 2, 3).
        public int CooldownOverride = -1;
        public int EnergyCostOverride = -1;

        public EffectDef[] Effects = System.Array.Empty<EffectDef>();

        // Nhân sát thương lên mục tiêu đang mang debuff, 0 = không có.
        public int DebuffedTargetDamageRate;

        // Chắc trúng khi tỉ lệ HP mục tiêu không quá mức này, 0 = không có.
        public int GuaranteedHitHpRate;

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
