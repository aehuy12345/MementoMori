using System.Collections.Generic;

namespace Shared.Combat
{
    /// <summary>
    /// 30 active skill của 15 nhân vật mẫu (NhanVatMau.md), nhập tay từ mô tả chữ trong TextResourceEnUsMB vì Master không có số liệu.
    /// Chỉ nhập bậc đầu của mỗi skill. Đây là số thử nghiệm, sẽ xem lại khi test cân bằng.
    /// "1 random enemy" là mục tiêu người chơi chọn (PRD.md mục 4.1), skill nhiều đòn theo KiNangThayDoi.md.
    /// </summary>
    public static class SampleSkills
    {
        public static readonly IReadOnlyDictionary<int, SkillDef> ById = Build();

        static Dictionary<int, SkillDef> Build()
        {
            var skills = new[]
            {
                // Monica
                Attack(1001, 10500, DamageType.Physical, TargetKind.SingleEnemy, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Heal, Target = EffectTarget.RandomAllies, Count = 3, Value = 6000 },
                }),
                Support(1002,
                    new EffectDef { Kind = EffectKind.Heal, Target = EffectTarget.LowestHpAlly, Value = 8000 },
                    new EffectDef { Kind = EffectKind.Stat, Target = EffectTarget.PreviousEffect, Stat = StatKind.Def, Value = 2000, Turns = 2 }),

                // Illya
                Attack(2001, 39000, DamageType.Physical, TargetKind.SingleEnemy, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Fainted, Turns = 2 },
                }),
                Attack(2002, 42000, DamageType.Physical, TargetKind.SingleEnemy),

                // Charlotte
                Attack(11001, 13000, DamageType.Physical, TargetKind.SingleEnemy, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Stat, Stat = StatKind.Atk, Value = -2000, Turns = 2 },
                }),
                Attack(11002, 12000, DamageType.Physical, TargetKind.SingleEnemy, hits: 3),

                // Arianrhod
                With(Attack(12001, 32000, DamageType.Physical, TargetKind.SingleEnemy, hits: 2), debuffedTargetDamageRate: 15000),
                Attack(12002, 29000, DamageType.Physical, TargetKind.RandomEnemies, targetCount: 2, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Stat, Stat = StatKind.Atk, Value = -4000, Turns = 2, Condition = EffectCondition.TargetAtkHigher },
                }),

                // Theodora
                Attack(13001, 42000, DamageType.Magical, TargetKind.HighestHpEnemies, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Bleed, Value = 500, Turns = 3 },
                }),
                Attack(13002, 39000, DamageType.Magical, TargetKind.HighestHpEnemies, targetCount: 2, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Stat, Stat = StatKind.Def, Value = -2000, Turns = 2, Chance = 5000 },
                }),

                // Petra
                Attack(14001, 48000, DamageType.Physical, TargetKind.LowestHpEnemies, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.SelfDamage, Target = EffectTarget.Self, Value = 1000, BeforeAttack = true },
                }),
                Support(14002,
                    new EffectDef { Kind = EffectKind.SelfDamage, Target = EffectTarget.Self, Value = 1000 },
                    new EffectDef { Kind = EffectKind.Stat, Target = EffectTarget.Self, Stat = StatKind.Atk, Scale = StatScale.TargetBaseByHp, Value = 1000, Turns = 4 }),

                // Shizu
                Attack(21001, 13000, DamageType.Physical, TargetKind.RandomEnemies, targetCount: 3),
                Attack(21002, 20000, DamageType.Physical, TargetKind.SingleEnemy),

                // Zara
                Attack(22001, 48000, DamageType.Physical, TargetKind.FrontEnemy, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Fainted, Turns = 1, Chance = 5000 },
                }),
                Attack(22002, 41000, DamageType.Physical, TargetKind.FrontAndAdjacent),

                // Libra
                With(Attack(24001, 41000, DamageType.Physical, TargetKind.LowestHpEnemies), guaranteedHitHpRate: 5000),
                Attack(24002, 38000, DamageType.Physical, TargetKind.RandomEnemies, targetCount: 3, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Stat, Stat = StatKind.Def, Value = -5000, Turns = 2, Chance = 7000 },
                }),

                // Merlyn
                Support(26001,
                    new EffectDef { Kind = EffectKind.DispelDebuff, Target = EffectTarget.HighestAtkAlly }),
                Attack(26002, 32000, DamageType.Magical, TargetKind.HighestHpRateEnemies, targetCount: 2, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.DispelBuff, BeforeAttack = true },
                }),

                // Garmr
                Attack(31001, 13000, DamageType.Physical, TargetKind.SingleEnemy, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Bleed, Value = 2000, Turns = 2, Chance = 5000 },
                }),
                Attack(31002, 11000, DamageType.Physical, TargetKind.RandomEnemies, targetCount: 3, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Stat, Stat = StatKind.Spd, Value = -2000, Turns = 2 },
                }),

                // Cherna
                Attack(33001, 21000, DamageType.Magical, TargetKind.SingleEnemy, hits: 5),
                Attack(33002, 36000, DamageType.Magical, TargetKind.SingleEnemy, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Fainted, Turns = 1, Chance = 5000 },
                    new EffectDef { Kind = EffectKind.Bleed, Value = 1000, Turns = 1, SharePreviousRoll = true },
                }),

                // Soteira
                Attack(34001, 16000, DamageType.Magical, TargetKind.SingleEnemy, hits: 6),
                Attack(34002, 39000, DamageType.Magical, TargetKind.HighestSpdEnemies, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Stat, Stat = StatKind.Spd, Value = -2000, Turns = 3 },
                }),

                // Olivia
                Support(38001,
                    new EffectDef { Kind = EffectKind.Stat, Target = EffectTarget.AllAllies, Stat = StatKind.Atk, Scale = StatScale.CasterAtk, Value = 1500, Turns = 2 }),
                Attack(38002, 35000, DamageType.Physical, TargetKind.SingleEnemy, hits: 4, baseCooldown: 6, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Shield, Target = EffectTarget.AllAllies, Value = 4000 },
                }),

                // Natasha
                Attack(41001, 55000, DamageType.Physical, TargetKind.SingleEnemy, hits: 3, effects: new[]
                {
                    new EffectDef { Kind = EffectKind.Fainted, Turns = 1, Chance = 5000, Condition = EffectCondition.TargetStrLower },
                }),
                Attack(41002, 51000, DamageType.Physical, TargetKind.RandomEnemies, targetCount: 3),
            };

            var byId = new Dictionary<int, SkillDef>();
            foreach (var skill in skills)
                byId.Add(skill.Id, skill);
            return byId;
        }

        static SkillDef Attack(int id, int multiplier, DamageType type, TargetKind target, int targetCount = 1, int hits = 1, int baseCooldown = 4, EffectDef[] effects = null)
        {
            return new SkillDef
            {
                Id = id,
                Multiplier = multiplier,
                DamageType = type,
                Target = target,
                TargetCount = targetCount,
                Hits = hits,
                BaseCooldown = baseCooldown,
                Effects = effects ?? System.Array.Empty<EffectDef>(),
            };
        }

        static SkillDef Support(int id, params EffectDef[] effects)
        {
            return new SkillDef { Id = id, Target = TargetKind.NoEnemy, BaseCooldown = 4, Effects = effects };
        }

        static SkillDef With(SkillDef skill, int debuffedTargetDamageRate = 0, int guaranteedHitHpRate = 0)
        {
            skill.DebuffedTargetDamageRate = debuffedTargetDamageRate;
            skill.GuaranteedHitHpRate = guaranteedHitHpRate;
            return skill;
        }
    }
}
