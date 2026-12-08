using Shared.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.BattleScene
{
    /// <summary>UI Battle Combat: attack + 2 skill buttons (only usable on Alpha's turn with Auto off) that pick the action, a target pick in BetaTeam and an Attack button that performs it, team HP bars, turn and energy, and a hamburger menu that drops down x1/x2 speed, settings and auto.</summary>
    public sealed class BattleCombatUI : MonoBehaviour
    {
        public Button AttackButton, Skill1Button, Skill2Button;
        [Tooltip("Nút hamburger, bấm để mở / đóng MenuDropdown.")]
        public Button MenuButton;
        public GameObject MenuDropdown;
        public Button SpeedButton, SettingButton, AutoButton;
        [Tooltip("Text (TMP) trong SpeedButton, hiện x1 / x2.")]
        public TMP_Text SpeedLabel;
        [Tooltip("Text (TMP) trong AutoButton, hiện Auto: Tắt / Auto: Bật.")]
        public TMP_Text AutoLabel;
        [Tooltip("Thanh máu chung của đội Alpha / Beta (HpbarAlpha, HpbarBeta).")]
        public TeamHpBar AlphaHpBar, BetaHpBar;
        [Tooltip("TurnCount trong Turn: số TURN của combat.")]
        public TMP_Text TurnCount;
        [Tooltip("Thanh năng lượng của đội Alpha / Beta (EnegybarAlpha, EnegybarBeta).")]
        public TeamEnergyBar AlphaEnergyBar, BetaEnergyBar;
        [Header("Chọn mục tiêu")]
        [Tooltip("2TeamsInfo: ẩn khi người chơi đang chọn đòn.")]
        public GameObject TeamsInfo;
        [Tooltip("BetaTeam: danh sách mục tiêu, hiện khi đòn đánh vào địch.")]
        public GameObject BetaTeamPanel;
        [Tooltip("witchCombatInfo trong BetaTeam, mỗi cái cần component Button. Thứ tự = thứ tự nhân vật đội Beta.")]
        public Button[] BetaTargets;
        [Tooltip("Nút Attack ngoài SkillBar: xám cho tới khi chọn mục tiêu, bấm thì thực hiện đòn.")]
        public Button ConfirmAttackButton;

        static readonly Color DamageColor = new Color(1f, 0.25f, 0.25f);
        static readonly Color BleedColor = new Color(0.6f, 0.05f, 0.1f);
        static readonly Color SelfColor = new Color(1f, 0.6f, 0.15f);
        static readonly Color HealColor = new Color(0.35f, 0.9f, 0.4f);
        static readonly Color GrayColor = new Color(0.7f, 0.7f, 0.7f);

        Battle battle;
        long[] hp; // HP per unit as of the last event shown, so the bars follow the events and not the final state
        ActionType? pending; // action picked in SkillBar, waiting for ConfirmAttackButton
        int target = -1;     // enemy unit index picked in BetaTeam

        /// <summary>True while Auto is on: the AI picks Alpha's actions.</summary>
        public bool Auto { get; private set; }

        /// <summary>True while BetaTeam (the target pick) is shown.</summary>
        public bool SelectingTarget => BetaTeamPanel.activeSelf;

        /// <summary>The command the player picked with the buttons, null until one is pressed.</summary>
        public BattleCommand? Chosen { get; private set; }

        void Awake()
        {
            AttackButton.onClick.AddListener(() => Choose(ActionType.NormalAttack));
            Skill1Button.onClick.AddListener(() => Choose(ActionType.Skill1));
            Skill2Button.onClick.AddListener(() => Choose(ActionType.Skill2));
            for (int i = 0; i < BetaTargets.Length; i++)
            {
                int slot = i;
                BetaTargets[i].onClick.AddListener(() => SelectTarget(slot));
            }
            ConfirmAttackButton.onClick.AddListener(Confirm);
            CloseSelection();
            SettingButton.onClick.AddListener(() => Debug.Log("[BattleCombatUI] Cài đặt"));
            MenuButton.onClick.AddListener(() => MenuDropdown.SetActive(!MenuDropdown.activeSelf));
            MenuDropdown.SetActive(false);
            SpeedButton.onClick.AddListener(() => SetSpeed(Time.timeScale > 1 ? 1 : 2));
            SetSpeed(Time.timeScale > 1 ? 2 : 1);
            AutoButton.onClick.AddListener(() => SetAuto(!Auto));
            // Auto is on by default until target selection exists.
            SetAuto(true);
        }

        /// <summary>New battle: full HP bars, starting turn and energy, buttons locked.</summary>
        public void Begin(Battle battle)
        {
            this.battle = battle;
            hp = new long[battle.Units.Count];
            foreach (var unit in battle.Units) hp[unit.Index] = unit.Hp;
            RefreshBar(Side.Player);
            RefreshBar(Side.Enemy);
            TurnCount.text = battle.Turn.ToString();
            AlphaEnergyBar.SetEnergy(battle.Energy(Side.Player));
            BetaEnergyBar.SetEnergy(battle.Energy(Side.Enemy));
            SetSkillsInteractable(false);
            CloseSelection();
        }

        /// <summary>Alpha's turn with Auto off: unlocks the actions the active unit can use and waits for a press (see Chosen).</summary>
        public void AskCommand()
        {
            Chosen = null;
            AttackButton.interactable = battle.Validate(Command(ActionType.NormalAttack)) == CommandError.None;
            Skill1Button.interactable = battle.Validate(Command(ActionType.Skill1)) == CommandError.None;
            Skill2Button.interactable = battle.Validate(Command(ActionType.Skill2)) == CommandError.None;
        }

        // SkillBar press: only picks the action. 2TeamsInfo hides, ConfirmAttackButton shows; an action on the enemy
        // also shows BetaTeam and keeps ConfirmAttackButton gray until a target is picked. Pressing another action switches.
        void Choose(ActionType action)
        {
            pending = action;
            bool enemy = AimsAtEnemy(action);
            if (!enemy) target = -1;
            TeamsInfo.SetActive(false);
            BetaTeamPanel.SetActive(enemy);
            if (enemy) RefreshTargets();
            ConfirmAttackButton.gameObject.SetActive(true);
            ConfirmAttackButton.interactable = !enemy || target >= 0;
        }

        // Slot i = Beta's i-th unit. Slots past the team size hide; dead units can't be picked.
        void RefreshTargets()
        {
            int first = FirstBetaUnit();
            for (int i = 0; i < BetaTargets.Length; i++)
            {
                int unit = first + i;
                bool exists = unit < battle.Units.Count;
                BetaTargets[i].gameObject.SetActive(exists);
                BetaTargets[i].interactable = exists && battle.Units[unit].IsAlive;
            }
        }

        void SelectTarget(int slot)
        {
            target = FirstBetaUnit() + slot;
            ConfirmAttackButton.interactable = true;
        }

        void Confirm()
        {
            var command = Command(pending.Value);
            Chosen = AimsAtEnemy(pending.Value) ? new BattleCommand(command.Actor, command.Action, target) : command;
            SetSkillsInteractable(false);
            CloseSelection();
        }

        // Back to the normal bar: 2TeamsInfo shown, BetaTeam and ConfirmAttackButton hidden.
        void CloseSelection()
        {
            pending = null;
            target = -1;
            TeamsInfo.SetActive(true);
            BetaTeamPanel.SetActive(false);
            ConfirmAttackButton.gameObject.SetActive(false);
        }

        // Alpha's units come first in Battle.Units, Beta's follow.
        int FirstBetaUnit()
        {
            int count = 0;
            foreach (var unit in battle.Units) if (unit.Side == Side.Player) count++;
            return count;
        }

        // A normal attack, or a skill whose target is not NoEnemy.
        bool AimsAtEnemy(ActionType action)
        {
            if (action == ActionType.NormalAttack) return true;
            var def = battle.Units[battle.ActiveUnit].Def;
            return (action == ActionType.Skill1 ? def.Skill1 : def.Skill2).Target != TargetKind.NoEnemy;
        }

        // Default target (the living enemy with the least HP), used to check the action and for actions without a picked target.
        BattleCommand Command(ActionType action)
        {
            var actor = battle.Units[battle.ActiveUnit];
            int target = -1;
            foreach (var unit in battle.Units)
                if (unit.Side != actor.Side && unit.IsAlive && (target < 0 || unit.Hp < battle.Units[target].Hp))
                    target = unit.Index;
            return new BattleCommand(actor.Index, action, target);
        }

        /// <summary>Shows one combat event: HP bars, floating numbers, turn and energy. Returns true when a floating text appeared.</summary>
        public bool Show(BattleEvent e)
        {
            switch (e.Type)
            {
                case BattleEventType.TurnStarted:
                    TurnCount.text = e.Value.ToString();
                    return false;
                case BattleEventType.EnergyChanged:
                    (e.Side == Side.Player ? AlphaEnergyBar : BetaEnergyBar).SetEnergy((int)e.Value);
                    return false;
                case BattleEventType.Damaged:
                    SetHp(e.Target, e.TargetHp, e.Crit ? "-" + e.Value + "!" : "-" + e.Value, DamageColor);
                    return true;
                case BattleEventType.BleedDamaged:
                    SetHp(e.Target, e.TargetHp, "-" + e.Value, BleedColor);
                    return true;
                case BattleEventType.SelfDamaged:
                    SetHp(e.Target, e.TargetHp, "-" + e.Value, SelfColor);
                    return true;
                case BattleEventType.Healed:
                    SetHp(e.Target, e.TargetHp, "+" + e.Value, HealColor);
                    return true;
                case BattleEventType.Missed:
                    Bar(e.Target).Float("Trượt", GrayColor);
                    return true;
                case BattleEventType.ShieldAbsorbed:
                    Bar(e.Target).Float("Chắn " + e.Value, GrayColor);
                    return true;
                case BattleEventType.EffectResisted:
                    Bar(e.Target).Float("Kháng", GrayColor);
                    return true;
                case BattleEventType.ActionSkipped:
                    Bar(e.Unit).Float("Mất lượt", GrayColor);
                    return true;
                default:
                    return false;
            }
        }

        void SetHp(int unit, long value, string text, Color color)
        {
            hp[unit] = value;
            RefreshBar(battle.Units[unit].Side);
            Bar(unit).Float(text, color);
        }

        // Team bar = HP left of the whole team / max HP of the whole team.
        void RefreshBar(Side side)
        {
            long sum = 0, max = 0;
            foreach (var unit in battle.Units)
                if (unit.Side == side) { sum += hp[unit.Index]; max += unit.MaxHp; }
            (side == Side.Player ? AlphaHpBar : BetaHpBar).SetHp(sum, max);
        }

        TeamHpBar Bar(int unit) => battle.Units[unit].Side == Side.Player ? AlphaHpBar : BetaHpBar;

        void SetSpeed(float speed)
        {
            Time.timeScale = speed;
            SpeedLabel.text = speed > 1 ? "x2" : "x1";
        }

        void SetAuto(bool on)
        {
            Auto = on;
            AutoLabel.text = on ? "Auto: Bật" : "Auto: Tắt";
            // Auto takes over the turn the player is picking for.
            if (on)
            {
                SetSkillsInteractable(false);
                CloseSelection();
            }
        }

        public void SetSkillsInteractable(bool interactable)
        {
            AttackButton.interactable = interactable;
            Skill1Button.interactable = interactable;
            Skill2Button.interactable = interactable;
        }

        void OnDestroy() => Time.timeScale = 1;
    }
}
