using System;
using System.Collections.Generic;

namespace Shared.Combat
{
    public enum Side
    {
        Player,
        Enemy,
    }

    public enum ActionType
    {
        NormalAttack,
        Skill1,
        Skill2,
    }

    public enum BattleResult
    {
        None,
        PlayerWin,
        PlayerLose,
    }

    public enum CommandError
    {
        None,
        BattleEnded,
        NotYourTurn,
        NoSuchSkill,
        OnCooldown,
        NotEnoughEnergy,
        InvalidTarget,
    }

    public readonly struct BattleCommand
    {
        public readonly int Actor;
        public readonly ActionType Action;
        public readonly int Target;

        public BattleCommand(int actor, ActionType action, int target = -1)
        {
            Actor = actor;
            Action = action;
            Target = target;
        }
    }

    /// <summary>Hiệu ứng đang gắn trên một unit.</summary>
    public sealed class ActiveEffect
    {
        public readonly EffectDef Def;
        public int TurnsLeft;

        // Lượng cố định lúc gắn: máu mỗi lần Bleed, lượng Shield còn lại, phần chỉ số cộng thêm (âm nếu giảm).
        public long Amount;

        // Hiệu ứng gắn trong chính pha của người mang chỉ bắt đầu đếm từ pha sau (KyNangChienDau.md mục 2.1).
        public bool SkipNextCountdown;

        public ActiveEffect(EffectDef def, int turnsLeft, long amount, bool skipNextCountdown)
        {
            Def = def;
            TurnsLeft = turnsLeft;
            Amount = amount;
            SkipNextCountdown = skipNextCountdown;
        }
    }

    public sealed class BattleUnit
    {
        public readonly int Index;
        public readonly Side Side;
        public readonly UnitDef Def;
        public readonly List<ActiveEffect> Effects = new List<ActiveEffect>();
        public long Hp;
        public int Skill1Cooldown;
        public int Skill2Cooldown;

        /// <summary>Chỉ số trong trận: chỉ số gốc cộng buff/debuff đang có.</summary>
        public CombatStats Stats;

        public BattleUnit(int index, Side side, UnitDef def)
        {
            Index = index;
            Side = side;
            Def = def;
            Hp = def.Stats.Hp;
            Stats = def.Stats.Clone();
        }

        public bool IsAlive => Hp > 0;
        public long MaxHp => Def.Stats.Hp;
    }

    /// <summary>
    /// Lõi trận tất định (design/flows/03-luot-combat.md). Cùng đội hình, seed và chuỗi lệnh thì ra cùng chuỗi sự kiện.
    /// Unit đánh số theo ô đội hình: phe người chơi trước, phe địch sau.
    /// </summary>
    public sealed class Battle
    {
        const int Full = 10000;

        readonly CombatBalance _balance;
        readonly SeededRng _rng;
        readonly List<BattleUnit> _units = new List<BattleUnit>();
        readonly List<BattleEvent> _events = new List<BattleEvent>();
        readonly List<int> _order = new List<int>();
        readonly int[] _energy = new int[2];
        int _orderPos;

        public int Turn { get; private set; }
        public BattleResult Result { get; private set; }

        /// <summary>Unit đang chờ lệnh, -1 nếu trận đã kết thúc.</summary>
        public int ActiveUnit { get; private set; } = -1;

        public IReadOnlyList<BattleUnit> Units => _units;
        public IReadOnlyList<BattleEvent> Events => _events;

        /// <summary>Các unit còn đi sau trong TURN này, theo thứ tự. Có thể gồm unit đã chết.</summary>
        public IReadOnlyList<int> UpcomingUnits => _order.GetRange(_orderPos, _order.Count - _orderPos);

        public Battle(IReadOnlyList<UnitDef> player, IReadOnlyList<UnitDef> enemy, ulong seed, CombatBalance balance)
        {
            AddTeam(player, Side.Player);
            AddTeam(enemy, Side.Enemy);
            _balance = balance;
            _rng = new SeededRng(seed);
            _energy[(int)Side.Player] = balance.EnergyStart;
            _energy[(int)Side.Enemy] = balance.EnergyStart;
            StartTurn(1);
            NextActor();
        }

        public int Energy(Side side)
        {
            return _energy[(int)side];
        }

        public int EnergyCost(ActionType action, SkillDef skill)
        {
            if (skill.EnergyCostOverride >= 0)
                return skill.EnergyCostOverride;
            return action == ActionType.Skill1 ? _balance.Skill1Cost : _balance.Skill2Cost;
        }

        /// <summary>Kiểm tra lệnh mà không đổi trạng thái trận.</summary>
        public CommandError Validate(BattleCommand command)
        {
            if (Result != BattleResult.None)
                return CommandError.BattleEnded;
            if (command.Actor != ActiveUnit)
                return CommandError.NotYourTurn;

            var actor = _units[ActiveUnit];
            if (command.Action != ActionType.NormalAttack)
            {
                var skill = GetSkill(actor, command.Action);
                if (skill == null)
                    return CommandError.NoSuchSkill;
                if (GetCooldown(actor, command.Action) > 0)
                    return CommandError.OnCooldown;
                if (_energy[(int)actor.Side] < EnergyCost(command.Action, skill))
                    return CommandError.NotEnoughEnergy;
                if (skill.Target != TargetKind.SingleEnemy)
                    return CommandError.None;
            }

            return IsLivingEnemy(actor, command.Target) ? CommandError.None : CommandError.InvalidTarget;
        }

        /// <summary>Thực hiện lệnh của unit đang tới lượt. Lệnh sai thì trả lỗi và không đổi gì.</summary>
        public CommandError Submit(BattleCommand command)
        {
            var error = Validate(command);
            if (error != CommandError.None)
                return error;

            var actor = _units[command.Actor];
            _events.Add(new BattleEvent(BattleEventType.ActionUsed, actor.Side, actor.Index, value: (int)command.Action));

            if (command.Action == ActionType.NormalAttack)
            {
                Strike(actor, _units[command.Target], 10000, actor.Def.NormalAttackType);
                AddEnergy(actor.Side, _balance.EnergyPerNormalAttack);
            }
            else
            {
                UseSkill(actor, command);
            }

            // Giảm ngay trong lượt vừa dùng: CD 2 nghĩa là dùng được mỗi 2 lượt hành động.
            actor.Skill1Cooldown = Math.Max(0, actor.Skill1Cooldown - 1);
            actor.Skill2Cooldown = Math.Max(0, actor.Skill2Cooldown - 1);
            CountDownEffects(actor);

            if (!CheckBattleEnd())
                NextActor();

            return CommandError.None;
        }

        // Hai phe cùng chết hết thì phe tấn công thua (G2). Bên khởi xướng trận luôn được truyền vào làm Side.Player.
        bool CheckBattleEnd()
        {
            if (!HasLivingUnit(Side.Player))
                End(BattleResult.PlayerLose);
            else if (!HasLivingUnit(Side.Enemy))
                End(BattleResult.PlayerWin);
            else
                return false;
            return true;
        }

        void AddTeam(IReadOnlyList<UnitDef> team, Side side)
        {
            if (team == null || team.Count < 1 || team.Count > 5)
                throw new ArgumentException("Mỗi phe phải có từ 1 đến 5 nhân vật.", nameof(team));
            foreach (var def in team)
                _units.Add(new BattleUnit(_units.Count, side, def));
        }

        void UseSkill(BattleUnit actor, BattleCommand command)
        {
            var skill = GetSkill(actor, command.Action);
            AddEnergy(actor.Side, -EnergyCost(command.Action, skill));

            if (command.Action == ActionType.Skill1)
                actor.Skill1Cooldown = skill.Cooldown;
            else
                actor.Skill2Cooldown = skill.Cooldown;

            var targets = SelectTargets(actor, skill, command.Target);

            ApplyEffects(actor, skill, true, targets, 0);

            var struck = new List<BattleUnit>();
            long totalDamage = 0;
            foreach (var firstTarget in targets)
            {
                var target = firstTarget;
                for (int i = 0; i < skill.Hits; i++)
                {
                    // Mục tiêu chết giữa chừng thì đòn còn lại chuyển sang địch ngẫu nhiên, hết địch thì dừng.
                    if (!target.IsAlive)
                    {
                        var living = LivingEnemies(actor);
                        if (living.Count == 0)
                            break;
                        target = living[_rng.NextInt(living.Count)];
                    }

                    int multiplier = skill.Multiplier;
                    if (skill.DebuffedTargetDamageRate > 0 && HasEffect(target, true))
                        multiplier = (int)Percent(multiplier, skill.DebuffedTargetDamageRate);
                    bool guaranteed = target.Hp * Full <= target.MaxHp * skill.GuaranteedHitHpRate;

                    var hit = Strike(actor, target, multiplier, skill.DamageType, guaranteed);
                    if (hit.Hit)
                    {
                        // Hiệu ứng sau đòn chỉ gieo một lần cho mỗi mục tiêu, dù trúng nhiều đòn.
                        if (!struck.Contains(target))
                            struck.Add(target);
                        totalDamage += hit.Damage;
                    }
                }
            }

            ApplyEffects(actor, skill, false, struck, totalDamage);
        }

        List<BattleUnit> SelectTargets(BattleUnit actor, SkillDef skill, int commandTarget)
        {
            switch (skill.Target)
            {
                case TargetKind.SingleEnemy:
                    return new List<BattleUnit> { _units[commandTarget] };
                case TargetKind.AllEnemies:
                    return LivingEnemies(actor);
                case TargetKind.RandomEnemies:
                    // Xác suất đều nhau: game chỉ nói ưu tiên ô đối diện, không công bố trọng số (KyNangChienDau.md mục 2.2).
                    return KeepRandom(LivingEnemies(actor), skill.TargetCount);
                case TargetKind.HighestHpEnemies:
                    return TopEnemies(actor, skill.TargetCount, (a, b) => b.Hp.CompareTo(a.Hp));
                case TargetKind.LowestHpEnemies:
                    return TopEnemies(actor, skill.TargetCount, (a, b) => a.Hp.CompareTo(b.Hp));
                case TargetKind.HighestHpRateEnemies:
                    return TopEnemies(actor, skill.TargetCount, (a, b) => checked(b.Hp * a.MaxHp).CompareTo(checked(a.Hp * b.MaxHp)));
                case TargetKind.HighestSpdEnemies:
                    return TopEnemies(actor, skill.TargetCount, (a, b) => b.Stats.Spd.CompareTo(a.Stats.Spd));
                case TargetKind.FrontAndAdjacent:
                    return FrontTargets(actor, true);
                case TargetKind.FrontEnemy:
                    return FrontTargets(actor, false);
                default:
                    return new List<BattleUnit>();
            }
        }

        // Đội hình là một hàng ô (suy luận): ô kề là ô liền trước và liền sau. Ô đối diện trống hoặc đã chết thì chọn ngẫu nhiên.
        List<BattleUnit> FrontTargets(BattleUnit actor, bool includeAdjacent)
        {
            var enemies = new List<BattleUnit>();
            int actorSlot = 0;
            foreach (var unit in _units)
            {
                if (unit.Side != actor.Side)
                    enemies.Add(unit);
                else if (unit.Index < actor.Index)
                    actorSlot++;
            }

            int center = actorSlot;
            if (center >= enemies.Count || !enemies[center].IsAlive)
            {
                var living = LivingEnemies(actor);
                center = enemies.IndexOf(living[_rng.NextInt(living.Count)]);
            }

            var targets = new List<BattleUnit> { enemies[center] };
            if (!includeAdjacent)
                return targets;
            if (center > 0 && enemies[center - 1].IsAlive)
                targets.Add(enemies[center - 1]);
            if (center + 1 < enemies.Count && enemies[center + 1].IsAlive)
                targets.Add(enemies[center + 1]);
            return targets;
        }

        // Hòa nhau thì chọn ô đứng trước (KyNangChienDau.md mục 2.2).
        List<BattleUnit> TopEnemies(BattleUnit actor, int count, Comparison<BattleUnit> order)
        {
            var enemies = LivingEnemies(actor);
            enemies.Sort((a, b) =>
            {
                int byOrder = order(a, b);
                return byOrder != 0 ? byOrder : a.Index.CompareTo(b.Index);
            });
            enemies.RemoveRange(Math.Min(count, enemies.Count), Math.Max(0, enemies.Count - count));
            return enemies;
        }

        List<BattleUnit> LivingEnemies(BattleUnit actor)
        {
            var enemies = new List<BattleUnit>();
            foreach (var unit in _units)
            {
                if (unit.Side != actor.Side && unit.IsAlive)
                    enemies.Add(unit);
            }
            return enemies;
        }

        /// <summary>Giữ lại tối đa count unit ngẫu nhiên, không trùng nhau.</summary>
        List<BattleUnit> KeepRandom(List<BattleUnit> units, int count)
        {
            count = Math.Min(count, units.Count);
            for (int i = 0; i < count; i++)
            {
                int pick = _rng.NextInt(i, units.Count);
                var swap = units[i];
                units[i] = units[pick];
                units[pick] = swap;
            }
            units.RemoveRange(count, units.Count - count);
            return units;
        }

        HitResult Strike(BattleUnit actor, BattleUnit target, int multiplier, DamageType type, bool guaranteedHit = false)
        {
            var hit = DamageCalculator.Roll(actor.Stats, target.Stats, actor.Def.Element, target.Def.Element, multiplier, type, _balance, _rng, guaranteedHit);
            if (!hit.Hit)
            {
                _events.Add(new BattleEvent(BattleEventType.Missed, actor.Side, actor.Index, target.Index));
                return hit;
            }

            long lost = AbsorbWithShield(target, hit.Damage);
            target.Hp = Math.Max(0, target.Hp - lost);
            _events.Add(new BattleEvent(BattleEventType.Damaged, actor.Side, actor.Index, target.Index, lost, hit.Crit, target.Hp));
            HandleDeath(target);
            return hit;
        }

        /// <summary>Shield hấp thụ theo thứ tự gắn. Trả về phần sát thương còn lại.</summary>
        long AbsorbWithShield(BattleUnit target, long damage)
        {
            long remaining = damage;
            for (int i = 0; i < target.Effects.Count && remaining > 0;)
            {
                var effect = target.Effects[i];
                if (effect.Def.Kind != EffectKind.Shield)
                {
                    i++;
                    continue;
                }

                long absorbed = Math.Min(effect.Amount, remaining);
                effect.Amount -= absorbed;
                remaining -= absorbed;
                _events.Add(new BattleEvent(BattleEventType.ShieldAbsorbed, target.Side, target: target.Index, value: absorbed));
                if (effect.Amount > 0)
                    i++;
                else
                    RemoveEffect(target, i);
            }
            return remaining;
        }

        // Nhân vật chết thì mất toàn bộ buff/debuff, hồi chiêu giữ nguyên (KyNangChienDau.md mục 2.6).
        void HandleDeath(BattleUnit unit)
        {
            if (unit.IsAlive)
                return;
            unit.Effects.Clear();
            RefreshStats(unit);
            _events.Add(new BattleEvent(BattleEventType.Died, unit.Side, target: unit.Index));
        }

        void ApplyEffects(BattleUnit actor, SkillDef skill, bool beforeAttack, List<BattleUnit> skillTargets, long totalDamage)
        {
            var lastRoll = new bool[_units.Count];
            var targets = skillTargets;
            foreach (var effect in skill.Effects)
            {
                if (effect.BeforeAttack != beforeAttack)
                    continue;

                if (effect.Target != EffectTarget.PreviousEffect)
                    targets = ResolveTargets(actor, effect, skillTargets);

                // Chốt ATK trước vòng lặp: buff cả đội không được tính theo ATK vừa buff cho chính người dùng.
                long casterAtk = actor.Stats.Atk;
                foreach (var target in targets)
                {
                    if (!target.IsAlive || !MeetsCondition(actor, target, effect.Condition))
                        continue;
                    // Không có buff để xua thì không gieo, để không tốn lần rút RNG.
                    if (effect.Kind == EffectKind.DispelBuff && !HasEffect(target, false))
                        continue;

                    if (effect.IsDebuff || effect.Kind == EffectKind.DispelBuff)
                    {
                        bool success = effect.SharePreviousRoll
                            ? lastRoll[target.Index]
                            : _rng.NextInt(Full) < DamageCalculator.DebuffChance(actor.Stats, target.Stats, effect.Chance, _balance);
                        lastRoll[target.Index] = success;
                        if (!success)
                        {
                            _events.Add(new BattleEvent(BattleEventType.EffectResisted, actor.Side, actor.Index, target.Index, effect: effect));
                            continue;
                        }
                    }

                    ApplyEffect(actor, target, effect, casterAtk, totalDamage);
                }
            }
        }

        List<BattleUnit> ResolveTargets(BattleUnit actor, EffectDef effect, List<BattleUnit> skillTargets)
        {
            if (effect.Target == EffectTarget.SkillTargets)
                return skillTargets;
            if (effect.Target == EffectTarget.Self)
                return new List<BattleUnit> { actor };

            var allies = new List<BattleUnit>();
            foreach (var unit in _units)
            {
                if (unit.Side == actor.Side && unit.IsAlive)
                    allies.Add(unit);
            }

            // Hòa nhau thì chọn ô đứng trước (KyNangChienDau.md mục 2.2).
            switch (effect.Target)
            {
                case EffectTarget.LowestHpAlly:
                {
                    var best = allies[0];
                    foreach (var ally in allies)
                    {
                        if (ally.Hp < best.Hp)
                            best = ally;
                    }
                    return new List<BattleUnit> { best };
                }
                case EffectTarget.HighestAtkAlly:
                {
                    var best = allies[0];
                    foreach (var ally in allies)
                    {
                        if (ally.Stats.Atk > best.Stats.Atk)
                            best = ally;
                    }
                    return new List<BattleUnit> { best };
                }
                case EffectTarget.RandomAllies:
                    return KeepRandom(allies, effect.Count);
                default:
                    return allies;
            }
        }

        internal static bool MeetsCondition(BattleUnit actor, BattleUnit target, EffectCondition condition)
        {
            switch (condition)
            {
                case EffectCondition.TargetAtkHigher: return target.Stats.Atk > actor.Stats.Atk;
                case EffectCondition.TargetStrLower: return target.Stats.Str < actor.Stats.Str;
                default: return true;
            }
        }

        void ApplyEffect(BattleUnit actor, BattleUnit target, EffectDef effect, long casterAtk, long totalDamage)
        {
            switch (effect.Kind)
            {
                case EffectKind.Heal:
                {
                    long healed = Math.Min(target.MaxHp - target.Hp, Percent(casterAtk, effect.Value));
                    target.Hp += healed;
                    _events.Add(new BattleEvent(BattleEventType.Healed, actor.Side, actor.Index, target.Index, healed, targetHp: target.Hp));
                    break;
                }
                case EffectKind.SelfDamage:
                {
                    long lost = Percent(target.Hp, effect.Value);
                    target.Hp -= lost;
                    _events.Add(new BattleEvent(BattleEventType.SelfDamaged, actor.Side, actor.Index, target.Index, lost, targetHp: target.Hp));
                    HandleDeath(target);
                    break;
                }
                case EffectKind.DispelDebuff:
                    DispelOne(target, true);
                    break;
                case EffectKind.DispelBuff:
                    DispelOne(target, false);
                    break;
                case EffectKind.Shield:
                    if (totalDamage > 0)
                        AddEffect(actor, target, effect, Percent(totalDamage, effect.Value));
                    break;
                case EffectKind.Stat:
                    AddEffect(actor, target, effect, StatAmount(casterAtk, target, effect));
                    break;
                case EffectKind.Bleed:
                    AddEffect(actor, target, effect, Percent(casterAtk, effect.Value));
                    break;
                default:
                    AddEffect(actor, target, effect, 0);
                    break;
            }
        }

        static long StatAmount(long casterAtk, BattleUnit target, EffectDef effect)
        {
            long baseStat = GetStat(target.Def.Stats, effect.Stat);
            switch (effect.Scale)
            {
                case StatScale.CasterAtk: return Percent(casterAtk, effect.Value);
                case StatScale.TargetBaseByHp: return checked(Percent(baseStat, effect.Value) * target.Hp) / target.MaxHp;
                default: return Percent(baseStat, effect.Value);
            }
        }

        void AddEffect(BattleUnit actor, BattleUnit target, EffectDef effect, long amount)
        {
            int existing = target.Effects.FindIndex(e => e.Def == effect
                || (e.Def.Kind == effect.Kind && (effect.Kind == EffectKind.Fainted || effect.Kind == EffectKind.Bleed)));

            if (existing >= 0 && (effect.Kind == EffectKind.Fainted || effect.Kind == EffectKind.Bleed))
            {
                // Fainted và Bleed không chồng: chỉ còn 1, giữ thời hạn và giá trị lớn nhất (KyNangChienDau.md mục 2.6).
                var current = target.Effects[existing];
                current.TurnsLeft = Math.Max(current.TurnsLeft, effect.Turns);
                current.Amount = Math.Max(current.Amount, amount);
                amount = current.Amount;
            }
            else
            {
                // Cùng nguồn thì bản mới đè bản cũ, khác nguồn thì chồng lên nhau.
                if (existing >= 0)
                    target.Effects.RemoveAt(existing);
                target.Effects.Add(new ActiveEffect(effect, effect.Turns, amount, target.Index == ActiveUnit));
            }

            RefreshStats(target);
            _events.Add(new BattleEvent(BattleEventType.EffectApplied, actor.Side, actor.Index, target.Index, amount, effect: effect));
        }

        // Luật gốc chỉ nói Buff Cover được ưu tiên. Dự án chưa có Buff Cover nên chọn ngẫu nhiên (suy luận).
        void DispelOne(BattleUnit target, bool debuff)
        {
            var candidates = new List<int>();
            for (int i = 0; i < target.Effects.Count; i++)
            {
                if (target.Effects[i].Def.IsDebuff == debuff)
                    candidates.Add(i);
            }
            if (candidates.Count > 0)
                RemoveEffect(target, candidates[_rng.NextInt(candidates.Count)]);
        }

        void RemoveEffect(BattleUnit unit, int index)
        {
            var effect = unit.Effects[index].Def;
            unit.Effects.RemoveAt(index);
            RefreshStats(unit);
            _events.Add(new BattleEvent(BattleEventType.EffectRemoved, unit.Side, target: unit.Index, effect: effect));
        }

        /// <summary>Thời hạn đếm theo pha hành động của người mang (KyNangChienDau.md mục 2.1). Turns = 0 là không có hạn.</summary>
        void CountDownEffects(BattleUnit unit)
        {
            for (int i = 0; i < unit.Effects.Count;)
            {
                var effect = unit.Effects[i];
                if (effect.SkipNextCountdown)
                {
                    effect.SkipNextCountdown = false;
                    i++;
                }
                else if (effect.Def.Turns > 0 && --effect.TurnsLeft <= 0)
                {
                    RemoveEffect(unit, i);
                }
                else
                {
                    i++;
                }
            }
        }

        // Shield hấp thụ cả Bleed là suy luận: văn bản gốc chỉ loại trừ sát thương liên tục ở Force Field, không ở Shield.
        void TickBleed(BattleUnit unit)
        {
            var bleed = unit.Effects.Find(e => e.Def.Kind == EffectKind.Bleed);
            if (bleed == null)
                return;

            long lost = AbsorbWithShield(unit, bleed.Amount);
            unit.Hp = Math.Max(0, unit.Hp - lost);
            _events.Add(new BattleEvent(BattleEventType.BleedDamaged, unit.Side, target: unit.Index, value: lost, targetHp: unit.Hp));
            HandleDeath(unit);
        }

        static void RefreshStats(BattleUnit unit)
        {
            long atk = 0, def = 0, spd = 0;
            foreach (var effect in unit.Effects)
            {
                if (effect.Def.Kind != EffectKind.Stat)
                    continue;
                if (effect.Def.Stat == StatKind.Atk)
                    atk += effect.Amount;
                else if (effect.Def.Stat == StatKind.Def)
                    def += effect.Amount;
                else
                    spd += effect.Amount;
            }

            unit.Stats.Atk = Math.Max(0, unit.Def.Stats.Atk + atk);
            unit.Stats.Def = Math.Max(0, unit.Def.Stats.Def + def);
            unit.Stats.Spd = Math.Max(0, unit.Def.Stats.Spd + spd);
        }

        static long GetStat(CombatStats stats, StatKind stat)
        {
            switch (stat)
            {
                case StatKind.Atk: return stats.Atk;
                case StatKind.Def: return stats.Def;
                default: return stats.Spd;
            }
        }

        internal static bool HasEffect(BattleUnit unit, bool debuff)
        {
            return unit.Effects.Exists(e => e.Def.IsDebuff == debuff);
        }

        static long Percent(long value, int rate)
        {
            return checked(value * rate) / Full;
        }

        void StartTurn(int turn)
        {
            Turn = turn;
            _events.Add(new BattleEvent(BattleEventType.TurnStarted, value: turn));

            if (turn >= 2)
            {
                AddEnergy(Side.Player, _balance.EnergyPerTurn);
                AddEnergy(Side.Enemy, _balance.EnergyPerTurn);
            }

            _order.Clear();
            foreach (var unit in _units)
            {
                if (unit.IsAlive)
                    _order.Add(unit.Index);
            }
            // Bằng SPD thì theo chỉ số unit, tức theo phe rồi ô đội hình.
            _order.Sort((a, b) =>
            {
                int bySpd = _units[b].Stats.Spd.CompareTo(_units[a].Stats.Spd);
                return bySpd != 0 ? bySpd : a.CompareTo(b);
            });
            _orderPos = 0;
        }

        void NextActor()
        {
            while (true)
            {
                while (_orderPos < _order.Count)
                {
                    var unit = _units[_order[_orderPos++]];
                    if (!unit.IsAlive)
                        continue;
                    ActiveUnit = unit.Index;
                    _events.Add(new BattleEvent(BattleEventType.ActionStarted, unit.Side, unit.Index));

                    TickBleed(unit);
                    if (!unit.IsAlive)
                    {
                        if (CheckBattleEnd())
                            return;
                        continue;
                    }

                    // Mất lượt: hiệu ứng vẫn đếm lùi, hồi chiêu không giảm (design/flows/03-luot-combat.md mục 1).
                    if (unit.Effects.Exists(e => e.Def.Kind == EffectKind.Fainted))
                    {
                        _events.Add(new BattleEvent(BattleEventType.ActionSkipped, unit.Side, unit.Index));
                        CountDownEffects(unit);
                        continue;
                    }
                    return;
                }

                // Hết số TURN tối đa thì phe tấn công (Side.Player) thua (G1).
                if (Turn >= _balance.MaxTurns)
                {
                    End(BattleResult.PlayerLose);
                    return;
                }
                StartTurn(Turn + 1);
            }
        }

        void AddEnergy(Side side, int amount)
        {
            int current = _energy[(int)side];
            int next = Math.Min(_balance.EnergyMax, current + amount);
            if (next == current)
                return;
            _energy[(int)side] = next;
            _events.Add(new BattleEvent(BattleEventType.EnergyChanged, side, value: next));
        }

        void End(BattleResult result)
        {
            Result = result;
            ActiveUnit = -1;
            _events.Add(new BattleEvent(BattleEventType.BattleEnded, value: (int)result));
        }

        bool HasLivingUnit(Side side)
        {
            foreach (var unit in _units)
            {
                if (unit.Side == side && unit.IsAlive)
                    return true;
            }
            return false;
        }

        bool IsLivingEnemy(BattleUnit actor, int index)
        {
            return index >= 0 && index < _units.Count && _units[index].Side != actor.Side && _units[index].IsAlive;
        }

        internal static SkillDef GetSkill(BattleUnit unit, ActionType action)
        {
            return action == ActionType.Skill1 ? unit.Def.Skill1 : unit.Def.Skill2;
        }

        internal static int GetCooldown(BattleUnit unit, ActionType action)
        {
            return action == ActionType.Skill1 ? unit.Skill1Cooldown : unit.Skill2Cooldown;
        }
    }
}
