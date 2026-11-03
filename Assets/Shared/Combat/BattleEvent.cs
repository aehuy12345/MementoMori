namespace Shared.Combat
{
    public enum BattleEventType
    {
        TurnStarted,    // Value = số TURN
        EnergyChanged,  // Side, Value = năng lượng mới
        ActionStarted,  // Unit
        ActionUsed,     // Unit, Value = (int)ActionType
        Damaged,        // Unit → Target, Value = máu mất sau khi Shield hấp thụ, Crit, TargetHp
        Missed,         // Unit → Target
        Died,           // Target
        ActionSkipped,  // Unit bị Fainted, mất pha hành động
        Healed,         // Unit → Target, Value = máu hồi thực tế, TargetHp
        BleedDamaged,   // Target, Value = máu mất sau khi Shield hấp thụ, TargetHp
        SelfDamaged,    // Unit, Value = máu mất, TargetHp
        ShieldAbsorbed, // Target, Value = lượng Shield hấp thụ
        EffectApplied,  // Unit → Target, Effect, Value = lượng hiệu ứng (Bleed, Shield, Stat)
        EffectResisted, // Unit → Target, Effect
        EffectRemoved,  // Target, Effect: hết hạn, bị xua hoặc Shield cạn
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
        public readonly EffectDef Effect;

        public BattleEvent(BattleEventType type, Side side = Side.Player, int unit = -1, int target = -1, long value = 0, bool crit = false, long targetHp = 0, EffectDef effect = null)
        {
            Type = type;
            Side = side;
            Unit = unit;
            Target = target;
            Value = value;
            Crit = crit;
            TargetHp = targetHp;
            Effect = effect;
        }
    }
}
