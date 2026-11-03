namespace Shared.Combat
{
    public enum BattleEventType
    {
        TurnStarted,    // Value = số TURN
        EnergyChanged,  // Side, Value = năng lượng mới
        ActionStarted,  // Unit
        ActionUsed,     // Unit, Value = (int)ActionType
        Damaged,        // Unit → Target, Value = sát thương, Crit, TargetHp
        Missed,         // Unit → Target
        Died,           // Target
        BattleEnded,    // Value = (int)BattleResult
    }

    /// <summary>Client chỉ phát lại các sự kiện này. Unit và Target là chỉ số trong Battle.Units.</summary>
    public readonly struct BattleEvent
    {
        public readonly BattleEventType Type;
        public readonly Side Side;
        public readonly int Unit;
        public readonly int Target;
        public readonly long Value;
        public readonly bool Crit;
        public readonly long TargetHp;

        public BattleEvent(BattleEventType type, Side side = Side.Player, int unit = -1, int target = -1, long value = 0, bool crit = false, long targetHp = 0)
        {
            Type = type;
            Side = side;
            Unit = unit;
            Target = target;
            Value = value;
            Crit = crit;
            TargetHp = targetHp;
        }
    }
}
