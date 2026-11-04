using System;
using System.Collections.Generic;
using Shared.Combat;

namespace Shared.AI
{
    /// <summary>
    /// AI chấm điểm (AI_Combat.md mục 4–8). Chỉ đọc trạng thái trận và không có trí nhớ giữa các lượt.
    /// Unit trong trận đánh số theo Battle.Units; settings cũng đánh số như vậy, thiếu thì dùng mặc định.
    /// </summary>
    public sealed class BattleAi
    {
        const int Full = 10000;

        readonly CombatBalance _balance;
        readonly ulong _seed;
        readonly AiProfile _profile;
        readonly IReadOnlyList<AutoSettings> _settings;

        public BattleAi(CombatBalance balance, ulong seed, AiProfile profile, IReadOnlyList<AutoSettings> settings = null)
        {
            _balance = balance;
            _seed = seed;
            _profile = profile;
            _settings = settings;
        }

        /// <summary>Chọn lệnh cho unit đang tới lượt.</summary>
        public BattleCommand Choose(Battle battle)
        {
            var actor = battle.Units[battle.ActiveUnit];
            var settings = SettingsOf(actor);
            var options = Options(battle, actor, settings, battle.Energy(actor.Side));

            if (TryFindKill(battle, actor, options, out var kill))
                return kill;

            // Luồng riêng theo TURN và unit: AI không rút RNG của trận và không cần nhớ gì giữa các lượt.
            var rng = new SeededRng(_seed, ((ulong)battle.Turn << 8) | (uint)actor.Index);
            int randomTarget = RandomTarget(battle, actor, settings, rng);

            var bestNormal = default(BattleCommand);
            var bestSkill = default(BattleCommand);
            long bestNormalScore = long.MinValue;
            long bestSkillScore = long.MinValue;
            foreach (var option in options)
            {
                long raw = Score(battle, actor, option, settings, randomTarget, settings.ManageEnergy);
                // Tắt tính toán năng lượng thì skill không có tác dụng vẫn không được dùng.
                if (option.Action != ActionType.NormalAttack && !settings.ManageEnergy && raw <= 0)
                    continue;

                long score = _profile.Noise > 0 ? raw + rng.NextInt(_profile.Noise) : raw;
                if (option.Action == ActionType.NormalAttack)
                {
                    if (score > bestNormalScore)
                    {
                        bestNormalScore = score;
                        bestNormal = option;
                    }
                }
                else if (score > bestSkillScore)
                {
                    bestSkillScore = score;
                    bestSkill = option;
                }
            }

            if (bestSkillScore == long.MinValue)
                return bestNormal;
            if (!settings.ManageEnergy)
                return bestSkill;
            if (bestNormalScore >= bestSkillScore)
                return bestNormal;
            return ShouldSaveEnergy(battle, actor, bestSkill, bestSkillScore) ? bestNormal : bestSkill;
        }

        AutoSettings SettingsOf(BattleUnit unit)
        {
            return _settings != null && unit.Index < _settings.Count && _settings[unit.Index] != null
                ? _settings[unit.Index]
                : AutoSettings.Default;
        }

        List<BattleCommand> Options(Battle battle, BattleUnit unit, AutoSettings settings, int energy)
        {
            var options = new List<BattleCommand>();
            AddTargets(battle, unit, ActionType.NormalAttack, options);
            if (settings.UseSkill1)
                AddSkill(battle, unit, ActionType.Skill1, energy, options);
            if (settings.UseSkill2)
                AddSkill(battle, unit, ActionType.Skill2, energy, options);
            return options;
        }

        static void AddSkill(Battle battle, BattleUnit unit, ActionType action, int energy, List<BattleCommand> options)
        {
            var skill = Battle.GetSkill(unit, action);
            if (skill == null || Battle.GetCooldown(unit, action) > 0 || energy < battle.EnergyCost(action, skill))
                return;

            if (skill.Target == TargetKind.SingleEnemy)
                AddTargets(battle, unit, action, options);
            else
                options.Add(new BattleCommand(unit.Index, action));
        }

        static void AddTargets(Battle battle, BattleUnit unit, ActionType action, List<BattleCommand> options)
        {
            foreach (var enemy in battle.Units)
            {
                if (enemy.Side != unit.Side && enemy.IsAlive)
                    options.Add(new BattleCommand(unit.Index, action, enemy.Index));
            }
        }

        // Luật cứng: có cách chắc chắn hạ được mục tiêu đã chọn thì dùng cách rẻ nhất (AI_Combat.md mục 5).
        bool TryFindKill(Battle battle, BattleUnit actor, List<BattleCommand> options, out BattleCommand kill)
        {
            kill = default;
            int lowestCost = int.MaxValue;
            foreach (var option in options)
            {
                var skill = Battle.GetSkill(actor, option.Action);
                int cost = option.Action == ActionType.NormalAttack ? 0 : battle.EnergyCost(option.Action, skill);
                if (option.Target >= 0 && cost < lowestCost && Kills(actor, option, skill, battle.Units[option.Target]))
                {
                    lowestCost = cost;
                    kill = option;
                }
            }
            return lowestCost != int.MaxValue;
        }

        bool Kills(BattleUnit actor, BattleCommand option, SkillDef skill, BattleUnit target)
        {
            bool isNormal = option.Action == ActionType.NormalAttack;
            int multiplier = isNormal ? Full : Multiplier(skill, target);
            var type = isNormal ? actor.Def.NormalAttackType : skill.DamageType;
            bool advantage = DamageCalculator.HasAdvantage(actor.Def.Element, target.Def.Element);

            long perHit = DamageCalculator.BeforeVariance(actor.Stats, target.Stats, multiplier, type, false, advantage, _balance);
            long lowest = Math.Max(1, Percent(perHit, Full - _balance.KDmgVar));
            return lowest * (isNormal ? 1 : skill.Hits) >= EffectiveHp(target);
        }

        // Mục tiêu ngẫu nhiên chỉ cần chốt một lần cho mỗi quyết định.
        static int RandomTarget(Battle battle, BattleUnit unit, AutoSettings settings, SeededRng rng)
        {
            if (settings.Target != TargetPreference.Random)
                return -1;
            var living = new List<int>();
            foreach (var enemy in battle.Units)
            {
                if (enemy.Side != unit.Side && enemy.IsAlive)
                    living.Add(enemy.Index);
            }
            return living[rng.NextInt(living.Count)];
        }

        // Mục 7: đồng đội đi sau có skill điểm cao hơn mà năng lượng không đủ cho cả hai thì nhường.
        bool ShouldSaveEnergy(Battle battle, BattleUnit actor, BattleCommand skillOption, long skillScore)
        {
            int energy = battle.Energy(actor.Side);
            int left = energy - battle.EnergyCost(skillOption.Action, Battle.GetSkill(actor, skillOption.Action));
            int afterYield = Math.Min(_balance.EnergyMax, energy + _balance.EnergyPerNormalAttack);

            foreach (int index in battle.UpcomingUnits)
            {
                var ally = battle.Units[index];
                if (ally.Side != actor.Side || !ally.IsAlive || ally.Effects.Exists(e => e.Def.Kind == EffectKind.Fainted))
                    continue;

                var settings = SettingsOf(ally);
                foreach (var option in Options(battle, ally, settings, afterYield))
                {
                    if (option.Action == ActionType.NormalAttack)
                        continue;
                    int cost = battle.EnergyCost(option.Action, Battle.GetSkill(ally, option.Action));
                    if (left < cost && Score(battle, ally, option, settings, -1, true) > skillScore)
                        return true;
                }
            }
            return false;
        }

        long Score(Battle battle, BattleUnit actor, BattleCommand option, AutoSettings settings, int randomTarget, bool countEnergy)
        {
            long score = 0;
            if (option.Target >= 0 && MatchesPreference(battle, actor, settings, option.Target, randomTarget))
                score += _profile.TargetPreference;

            if (option.Action == ActionType.NormalAttack)
            {
                var target = battle.Units[option.Target];
                score += _profile.Damage * HpRate(ExpectedDamage(actor, target, Full, actor.Def.NormalAttackType, 1, false), target);
                if (countEnergy)
                    score += _profile.EnergyCost * (Math.Min(_balance.EnergyMax, battle.Energy(actor.Side) + _balance.EnergyPerNormalAttack) - battle.Energy(actor.Side));
                return score;
            }

            var skill = Battle.GetSkill(actor, option.Action);
            if (countEnergy)
                score -= _profile.EnergyCost * battle.EnergyCost(option.Action, skill);

            var enemies = SkillTargets(battle, actor, skill, option.Target);
            long totalDamage = 0;
            foreach (var share in enemies)
            {
                if (skill.Target == TargetKind.NoEnemy)
                    break;
                bool guaranteed = share.Unit.Hp * Full <= share.Unit.MaxHp * skill.GuaranteedHitHpRate;
                long damage = Percent(ExpectedDamage(actor, share.Unit, Multiplier(skill, share.Unit), skill.DamageType, skill.Hits, guaranteed), share.Rate);
                totalDamage += damage;
                score += _profile.Damage * HpRate(damage, share.Unit);
            }

            var previous = enemies;
            foreach (var effect in skill.Effects)
            {
                if (effect.Target != EffectTarget.PreviousEffect)
                    previous = EffectTargets(battle, actor, effect, enemies);
                foreach (var share in previous)
                    score += Percent(EffectScore(actor, share.Unit, effect, totalDamage), share.Rate);
            }
            return score;
        }

        static bool MatchesPreference(Battle battle, BattleUnit actor, AutoSettings settings, int target, int randomTarget)
        {
            switch (settings.Target)
            {
                case TargetPreference.LowestHp:
                    foreach (var enemy in battle.Units)
                    {
                        if (enemy.Side != actor.Side && enemy.IsAlive && enemy.Hp < battle.Units[target].Hp)
                            return false;
                    }
                    return true;
                case TargetPreference.Healer:
                    return IsHealer(battle.Units[target]);
                case TargetPreference.Random:
                    return target == randomTarget;
                default:
                    return false;
            }
        }

        static bool IsHealer(BattleUnit unit)
        {
            return HasHeal(unit.Def.Skill1) || HasHeal(unit.Def.Skill2);
        }

        static bool HasHeal(SkillDef skill)
        {
            return skill != null && Array.Exists(skill.Effects, e => e.Kind == EffectKind.Heal);
        }

        /// <summary>Một người có thể bị ảnh hưởng, kèm xác suất (phần vạn) người đó nằm trong số mục tiêu.</summary>
        readonly struct TargetShare
        {
            public readonly BattleUnit Unit;
            public readonly int Rate;

            public TargetShare(BattleUnit unit, int rate)
            {
                Unit = unit;
                Rate = rate;
            }
        }

        // Skill nhiều mục tiêu được tính trung bình trên mọi địch, kể cả skill chọn theo HP hay ô đối diện:
        // chỉ cần ước lượng để chấm điểm, không cần đúng người. Lõi trận vẫn tự chọn mục tiêu thật.
        static List<TargetShare> SkillTargets(Battle battle, BattleUnit actor, SkillDef skill, int target)
        {
            if (skill.Target == TargetKind.NoEnemy)
                return new List<TargetShare>();
            if (skill.Target == TargetKind.SingleEnemy)
                return new List<TargetShare> { new TargetShare(battle.Units[target], Full) };

            int count;
            switch (skill.Target)
            {
                case TargetKind.AllEnemies: count = int.MaxValue; break;
                case TargetKind.FrontEnemy: count = 1; break;
                case TargetKind.FrontAndAdjacent: count = 3; break;
                default: count = skill.TargetCount; break;
            }
            return Spread(battle, u => u.Side != actor.Side, count);
        }

        static List<TargetShare> EffectTargets(Battle battle, BattleUnit actor, EffectDef effect, List<TargetShare> enemies)
        {
            switch (effect.Target)
            {
                case EffectTarget.SkillTargets:
                    return enemies;
                case EffectTarget.Self:
                    return new List<TargetShare> { new TargetShare(actor, Full) };
                case EffectTarget.AllAllies:
                    return Spread(battle, u => u.Side == actor.Side, int.MaxValue);
                case EffectTarget.RandomAllies:
                    return Spread(battle, u => u.Side == actor.Side, effect.Count);
                case EffectTarget.LowestHpAlly:
                    return new List<TargetShare> { new TargetShare(BestAlly(battle, actor, (a, b) => a.Hp < b.Hp), Full) };
                case EffectTarget.HighestAtkAlly:
                    return new List<TargetShare> { new TargetShare(BestAlly(battle, actor, (a, b) => a.Stats.Atk > b.Stats.Atk), Full) };
                default:
                    return new List<TargetShare>();
            }
        }

        static List<TargetShare> Spread(Battle battle, Func<BattleUnit, bool> filter, int count)
        {
            var units = new List<BattleUnit>();
            foreach (var unit in battle.Units)
            {
                if (unit.IsAlive && filter(unit))
                    units.Add(unit);
            }

            var shares = new List<TargetShare>();
            int rate = (int)(Math.Min(count, units.Count) * (long)Full / Math.Max(1, units.Count));
            foreach (var unit in units)
                shares.Add(new TargetShare(unit, rate));
            return shares;
        }

        // Hòa nhau thì chọn ô đứng trước, giống Battle.ResolveTargets.
        static BattleUnit BestAlly(Battle battle, BattleUnit actor, Func<BattleUnit, BattleUnit, bool> isBetter)
        {
            BattleUnit best = actor;
            bool found = false;
            foreach (var unit in battle.Units)
            {
                if (unit.Side != actor.Side || !unit.IsAlive)
                    continue;
                if (!found || isBetter(unit, best))
                    best = unit;
                found = true;
            }
            return best;
        }

        long EffectScore(BattleUnit actor, BattleUnit target, EffectDef effect, long totalDamage)
        {
            if (!Battle.MeetsCondition(actor, target, effect.Condition))
                return 0;

            int chance = effect.IsDebuff || effect.Kind == EffectKind.DispelBuff
                ? DamageCalculator.DebuffChance(actor.Stats, target.Stats, effect.Chance, _balance)
                : Full;

            switch (effect.Kind)
            {
                case EffectKind.Heal:
                    return _profile.Heal * HpRate(Math.Min(target.MaxHp - target.Hp, Percent(actor.Stats.Atk, effect.Value)), target);
                case EffectKind.SelfDamage:
                    return -_profile.Heal * HpRate(Percent(target.Hp, effect.Value), target);
                case EffectKind.Shield:
                    return effect.BeforeAttack ? 0 : _profile.Shield * HpRate(Percent(totalDamage, effect.Value), target);
                case EffectKind.Bleed:
                    return Percent(_profile.Damage * HpRate(Percent(actor.Stats.Atk, effect.Value), target) * AddedTurns(target, effect), chance);
                case EffectKind.Fainted:
                    return _profile.Fainted * (long)chance * AddedTurns(target, effect);
                case EffectKind.Stat:
                    return effect.Value > 0
                        ? (long)_profile.Buff * effect.Value * AddedTurns(target, effect)
                        : Percent((long)_profile.Debuff * -effect.Value * AddedTurns(target, effect), chance);
                case EffectKind.DispelDebuff:
                    return Battle.HasEffect(target, true) ? (long)_profile.Dispel * Full : 0;
                case EffectKind.DispelBuff:
                    return Battle.HasEffect(target, false) ? (long)_profile.Dispel * chance : 0;
                default:
                    return 0;
            }
        }

        // Số lượt hiệu ứng thực sự được thêm: gắn lại lên mục tiêu đang có thì chỉ tính phần kéo dài.
        static int AddedTurns(BattleUnit target, EffectDef effect)
        {
            var existing = target.Effects.Find(e => e.Def == effect
                || (e.Def.Kind == effect.Kind && (effect.Kind == EffectKind.Fainted || effect.Kind == EffectKind.Bleed)));
            if (effect.Turns == 0)
                return existing == null ? 1 : 0;
            return existing == null ? effect.Turns : Math.Max(0, effect.Turns - existing.TurnsLeft);
        }

        long ExpectedDamage(BattleUnit actor, BattleUnit target, int multiplier, DamageType type, int hits, bool guaranteed)
        {
            bool advantage = DamageCalculator.HasAdvantage(actor.Def.Element, target.Def.Element);
            long normal = DamageCalculator.BeforeVariance(actor.Stats, target.Stats, multiplier, type, false, advantage, _balance);
            long crit = DamageCalculator.BeforeVariance(actor.Stats, target.Stats, multiplier, type, true, advantage, _balance);
            int critChance = type == DamageType.Direct ? 0 : DamageCalculator.CritChance(actor.Stats, target.Stats, advantage, _balance);
            int hitChance = guaranteed ? Full : DamageCalculator.HitChance(actor.Stats, target.Stats, advantage, _balance);

            long perHit = Percent(normal, Full - critChance) + Percent(crit, critChance);
            return Math.Min(Percent(perHit, hitChance) * hits, EffectiveHp(target));
        }

        static int Multiplier(SkillDef skill, BattleUnit target)
        {
            return skill.DebuffedTargetDamageRate > 0 && Battle.HasEffect(target, true)
                ? (int)Percent(skill.Multiplier, skill.DebuffedTargetDamageRate)
                : skill.Multiplier;
        }

        static long EffectiveHp(BattleUnit unit)
        {
            long hp = unit.Hp;
            foreach (var effect in unit.Effects)
            {
                if (effect.Def.Kind == EffectKind.Shield)
                    hp += effect.Amount;
            }
            return hp;
        }

        static long HpRate(long amount, BattleUnit unit)
        {
            return checked(amount * Full) / unit.MaxHp;
        }

        static long Percent(long value, int rate)
        {
            return checked(value * rate) / Full;
        }
    }
}
