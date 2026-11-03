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

    public sealed class BattleUnit
    {
        public readonly int Index;
        public readonly Side Side;
        public readonly UnitDef Def;
        public long Hp;
        public int Skill1Cooldown;
        public int Skill2Cooldown;

        public BattleUnit(int index, Side side, UnitDef def)
        {
            Index = index;
            Side = side;
            Def = def;
            Hp = def.Stats.Hp;
        }

        public bool IsAlive => Hp > 0;
    }

    /// <summary>
    /// Lõi trận tất định (design/flows/03-luot-combat.md). Cùng đội hình, seed và chuỗi lệnh thì ra cùng chuỗi sự kiện.
    /// Unit đánh số theo ô đội hình: phe người chơi trước, phe địch sau.
    /// </summary>
    public sealed class Battle
    {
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
                if (skill.Target == TargetKind.AllEnemies)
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

            // Hai phe cùng chết hết thì phe tấn công thua (G2). Bên khởi xướng trận luôn được truyền vào làm Side.Player.
            if (!HasLivingUnit(Side.Player))
                End(BattleResult.PlayerLose);
            else if (!HasLivingUnit(Side.Enemy))
                End(BattleResult.PlayerWin);
            else
                NextActor();

            return CommandError.None;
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

            if (skill.Target == TargetKind.SingleEnemy)
            {
                Strike(actor, _units[command.Target], skill.Multiplier, skill.DamageType);
                return;
            }

            foreach (var unit in _units)
            {
                if (unit.Side != actor.Side && unit.IsAlive)
                    Strike(actor, unit, skill.Multiplier, skill.DamageType);
            }
        }

        void Strike(BattleUnit actor, BattleUnit target, int multiplier, DamageType type)
        {
            var hit = DamageCalculator.Roll(actor.Def.Stats, target.Def.Stats, actor.Def.Element, target.Def.Element, multiplier, type, _balance, _rng);
            if (!hit.Hit)
            {
                _events.Add(new BattleEvent(BattleEventType.Missed, actor.Side, actor.Index, target.Index));
                return;
            }

            target.Hp = Math.Max(0, target.Hp - hit.Damage);
            _events.Add(new BattleEvent(BattleEventType.Damaged, actor.Side, actor.Index, target.Index, hit.Damage, hit.Crit, target.Hp));
            if (!target.IsAlive)
                _events.Add(new BattleEvent(BattleEventType.Died, target.Side, target: target.Index));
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
                int bySpd = _units[b].Def.Stats.Spd.CompareTo(_units[a].Def.Stats.Spd);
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

        static SkillDef GetSkill(BattleUnit unit, ActionType action)
        {
            return action == ActionType.Skill1 ? unit.Def.Skill1 : unit.Def.Skill2;
        }

        static int GetCooldown(BattleUnit unit, ActionType action)
        {
            return action == ActionType.Skill1 ? unit.Skill1Cooldown : unit.Skill2Cooldown;
        }
    }
}
