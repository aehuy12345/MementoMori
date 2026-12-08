using System.Collections.Generic;
using Shared.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game.BattleScene
{
    /// <summary>Where Alpha's camera looks: Home = spline end on the witch, Enemy = AlphaActionPoint on BetaPoint,
    /// SelfBuff / TeamBuff = BetaActionPoint on AlphaPoint (witch alone / podium formation alone).</summary>
    public enum Shot { Home, Enemy, SelfBuff, TeamBuff }

    /// <summary>UI Battle Combat: attack + 2 skill buttons (only usable on Alpha's turn with Auto off) that pick the action, a target pick in BetaTeam and a Confirm button that performs it, character HP bars, turn and energy, and a hamburger menu that drops down x1/x2 speed, settings and auto.</summary>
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
        [Tooltip("TurnCount trong Action Info/Turn: số TURN của combat.")]
        public TMP_Text TurnCount;
        [Tooltip("Thanh năng lượng của đội Alpha / Beta (EnegybarAlpha, EnegybarBeta trong Action Info).")]
        public TeamEnergyBar AlphaEnergyBar, BetaEnergyBar;
        [Tooltip("5 Image CharacterIMG trong AlphaTeam / BetaTeam, theo thứ tự ô. Nhận icon IconWitch của đội lúc vào trận.")]
        public Image[] AlphaIcons, BetaIcons;
        [Tooltip("5 HpBar (có TeamHpBar) trong witchCombatInfo của AlphaTeam / BetaTeam, theo thứ tự ô: máu riêng từng nhân vật.")]
        public TeamHpBar[] AlphaUnitBars, BetaUnitBars;
        [Tooltip("Text (TMP) mẫu cho số nổi, để ẩn. Mỗi số nổi là một bản sao đặt vào HpBar của nhân vật bị ảnh hưởng.")]
        public TMP_Text FloatTemplate;
        [Header("Chọn mục tiêu")]
        [Tooltip("AlphaTeam: hiện mọi lúc, trừ khi camera Alpha nhìn BetaPoint để chọn mục tiêu.")]
        [FormerlySerializedAs("IdlePlayer")] public GameObject AlphaTeam;
        [Tooltip("BetaTeam: chỉ hiện khi camera Alpha nhìn BetaPoint để chọn mục tiêu.")]
        [FormerlySerializedAs("AttackEnemy")] public GameObject BetaTeam;
        [Tooltip("witchCombatInfo trong BetaTeam, mỗi cái cần component Button. Thứ tự = thứ tự nhân vật đội Beta.")]
        public Button[] BetaTargets;
        [Tooltip("ConfirmButton: mặc định ẩn, hiện khi camera tới góc của đòn đang chọn. Đòn đánh địch: xám cho tới khi chọn mục tiêu.")]
        public Button ConfirmButton;

        static readonly Color DamageColor = new Color(1f, 0.25f, 0.25f);
        static readonly Color BleedColor = new Color(0.6f, 0.05f, 0.1f);
        static readonly Color SelfColor = new Color(1f, 0.6f, 0.15f);
        static readonly Color HealColor = new Color(0.35f, 0.9f, 0.4f);
        static readonly Color GrayColor = new Color(0.7f, 0.7f, 0.7f);
        static readonly Color DeadColor = new Color(0.35f, 0.35f, 0.35f); // icon tint of a slot whose unit has 0 HP
        const float HighlightScale = 1.2f;   // enlarged slots (actor, picked target, units hit) grow to this size
        /// <summary>Time a slot takes to grow to HighlightScale (unscaled).</summary>
        public const float HighlightSeconds = 0.15f;

        Battle battle;
        long[] hp; // HP per unit as of the last event shown, so the bars follow the events and not the final state
        ActionType? pending; // action picked in SkillBar, waiting for ConfirmButton
        int target = -1;     // enemy unit index picked in BetaTeam
        // Enlarged slots, by unit index, kept until the next turn starts: the acting unit, the target the player
        // picked (kept through the action) and the Alpha units hit by Beta's action.
        int actor = -1, picked = -1;
        readonly HashSet<int> hits = new HashSet<int>();
        int iconUnit = -1; // Alpha unit whose skill icons the buttons show
        const string SkillIconFolder = "AbilityWitch"; // Addressable address of Assets/Assets/AbilityWitch
        readonly Dictionary<int, AsyncOperationHandle<Sprite>> skillIcons = new Dictionary<int, AsyncOperationHandle<Sprite>>(); // by skill id, kept until OnDestroy

        /// <summary>True while Auto is on: the AI picks Alpha's actions.</summary>
        public bool Auto { get; private set; }

        /// <summary>The camera shot the picked (not yet confirmed) action wants, null when nothing is picked.</summary>
        public Shot? Picking => pending.HasValue ? ShotOf(battle, battle.ActiveUnit, pending.Value) : null;

        /// <summary>The command the player picked with the buttons, null until one is pressed.</summary>
        public BattleCommand? Chosen { get; private set; }

        void Awake()
        {
            AttackButton.onClick.AddListener(() => Choose(ActionType.NormalAttack));
            Skill1Button.onClick.AddListener(() => Choose(ActionType.Skill1));
            Skill2Button.onClick.AddListener(() => Choose(ActionType.Skill2));
            // The skill buttons show their icon as is: white so the Image color doesn't tint it.
            Skill1Button.image.color = Color.white;
            Skill2Button.image.color = Color.white;
            for (int i = 0; i < BetaTargets.Length; i++)
            {
                int slot = i;
                BetaTargets[i].onClick.AddListener(() => SelectTarget(slot));
            }
            ConfirmButton.onClick.AddListener(Confirm);
            CloseSelection();
            SettingButton.onClick.AddListener(() => Debug.Log("[BattleCombatUI] Cài đặt"));
            MenuButton.onClick.AddListener(() => MenuDropdown.SetActive(!MenuDropdown.activeSelf));
            MenuDropdown.SetActive(false);
            SpeedButton.onClick.AddListener(() => SetSpeed(Time.timeScale > 1 ? 1 : 2));
            SetSpeed(Time.timeScale > 1 ? 2 : 1);
            AutoButton.onClick.AddListener(() => SetAuto(!Auto));
            // Auto is off by default: the player picks Alpha's actions.
            SetAuto(false);
        }

        /// <summary>New battle: team icons, full HP bars, starting turn and energy, buttons locked.</summary>
        public void Begin(Battle battle, IReadOnlyList<Sprite> alphaIcons, IReadOnlyList<Sprite> betaIcons)
        {
            this.battle = battle;
            SetIcons(AlphaIcons, alphaIcons);
            SetIcons(BetaIcons, betaIcons);
            hp = new long[battle.Units.Count];
            foreach (var unit in battle.Units)
            {
                hp[unit.Index] = unit.Hp;
                RefreshUnitBar(unit.Index);
            }
            TurnCount.text = battle.Turn.ToString();
            AlphaEnergyBar.SetEnergy(battle.Energy(Side.Player));
            BetaEnergyBar.SetEnergy(battle.Energy(Side.Enemy));
            SetSkillsInteractable(false);
            actor = battle.ActiveUnit;
            picked = -1;
            hits.Clear();
            foreach (var bar in AlphaUnitBars) bar.transform.parent.localScale = Vector3.one;
            foreach (var bar in BetaUnitBars) bar.transform.parent.localScale = Vector3.one;
            // Until Alpha's first turn the skill buttons show its first unit's icons.
            foreach (var unit in battle.Units)
                if (unit.Side == Side.Player) { ShowSkillIcons(unit.Index); break; }
            CloseSelection();
        }

        /// <summary>Called under black when Alpha's camera changes shot, and when the acting team changes. BetaTeam shows while
        /// an enemy action waits for its target and the camera looks at BetaPoint, AlphaTeam otherwise; on Beta's turn both show.
        /// ConfirmButton shows while the picked action waits at its shot.</summary>
        public void ShowPanels(Shot camera)
        {
            var picking = Picking;
            bool enemy = picking == Shot.Enemy && camera == Shot.Enemy;
            // The turn's actor, not battle.ActiveUnit: Submit already moves that to the next unit (-1 once the battle ends).
            bool betaTurn = actor >= 0 && battle.Units[actor].Side == Side.Enemy;
            if (betaTurn) RefreshTargets();
            BetaTeam.SetActive(enemy || betaTurn);
            AlphaTeam.SetActive(!enemy);
            ConfirmButton.gameObject.SetActive(picking.HasValue && picking == camera);
        }

        /// <summary>A unit's turn starts: its slot grows, the slots enlarged during the last turn shrink back.
        /// Call before the camera switches team, so ShowPanels under that black already knows whose turn it is.</summary>
        public void StartTurn(int unit)
        {
            actor = unit;
            picked = -1;
            hits.Clear();
            if (battle.Units[unit].Side == Side.Player) ShowSkillIcons(unit);
        }

        // Address of a skill icon in the Addressable folder Assets/Assets/AbilityWitch: skill id = character id * 1000 + n.
        static string SkillIconAddress(int skillId) => $"{SkillIconFolder}/CHR_{skillId / 1000:D6}/CSK_{skillId:D9}.png";

        // Skill1Button / Skill2Button show the icons of the Alpha unit whose turn it is (kept through Beta's turns).
        void ShowSkillIcons(int unit)
        {
            iconUnit = unit;
            var def = battle.Units[unit].Def;
            ShowSkillIcon(Skill1Button, def.Skill1.Id, unit);
            ShowSkillIcon(Skill2Button, def.Skill2.Id, unit);
        }

        void ShowSkillIcon(Button button, int skillId, int unit)
        {
            if (!skillIcons.TryGetValue(skillId, out var handle))
            {
                var address = SkillIconAddress(skillId);
                handle = Addressables.LoadAssetAsync<Sprite>(address);
                skillIcons[skillId] = handle;
                handle.Completed += h =>
                {
                    if (h.Status != AsyncOperationStatus.Succeeded) Debug.LogWarning($"Không nạp được icon kĩ năng {address}.", this);
                };
            }
            if (handle.IsDone) button.image.sprite = handle.Result;
            else handle.Completed += h => { if (iconUnit == unit) button.image.sprite = h.Result; };
        }

        /// <summary>Beta's action was submitted: the Alpha units it hits (events from index `from`) grow before the HP drops.
        /// Returns true when at least one grew.</summary>
        public bool MarkHits(int from)
        {
            for (int i = from; i < battle.Events.Count; i++)
            {
                var e = battle.Events[i];
                bool hit = e.Type == BattleEventType.Damaged || e.Type == BattleEventType.Missed
                    || e.Type == BattleEventType.ShieldAbsorbed || e.Type == BattleEventType.EffectResisted;
                if (hit && battle.Units[e.Target].Side == Side.Player) hits.Add(e.Target);
            }
            return hits.Count > 0;
        }

        /// <summary>Alpha's turn with Auto off: unlocks the actions the active unit can use and waits for a press (see Chosen).</summary>
        public void AskCommand()
        {
            Chosen = null;
            AttackButton.interactable = battle.Validate(Command(ActionType.NormalAttack)) == CommandError.None;
            Skill1Button.interactable = battle.Validate(Command(ActionType.Skill1)) == CommandError.None;
            Skill2Button.interactable = battle.Validate(Command(ActionType.Skill2)) == CommandError.None;
        }

        // SkillBar press: only picks the action, the camera then blinks to its shot and calls ShowPanels.
        // An action on the enemy keeps ConfirmButton gray until a target is picked. Pressing another action switches.
        void Choose(ActionType action)
        {
            pending = action;
            bool enemy = Picking == Shot.Enemy;
            if (!enemy) target = picked = -1;
            if (enemy) RefreshTargets();
            ConfirmButton.interactable = !enemy || target >= 0;
            // Alpha's energy bar blinks the cells the action will spend (all red outlines at 0 energy).
            var def = battle.Units[battle.ActiveUnit].Def;
            int cost = action == ActionType.NormalAttack ? 0
                : battle.EnergyCost(action, action == ActionType.Skill1 ? def.Skill1 : def.Skill2);
            AlphaEnergyBar.ShowCost(cost);
        }

        // Slot i shows the team's i-th icon; slots without a character get no sprite.
        static void SetIcons(Image[] slots, IReadOnlyList<Sprite> icons)
        {
            for (int i = 0; i < slots.Length; i++)
                slots[i].sprite = i < icons.Count ? icons[i] : null;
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

        // Only while an enemy action waits for its target (BetaTeam also shows on Beta's turn, where a press does nothing).
        void SelectTarget(int slot)
        {
            if (Picking != Shot.Enemy) return;
            target = picked = FirstBetaUnit() + slot;
            ConfirmButton.interactable = true;
        }

        // Enlarged slots (witchCombatInfo, parent of the unit's HpBar) grow smoothly to HighlightScale, the others shrink back to 1.
        void Update()
        {
            if (battle == null) return;
            float step = (HighlightScale - 1) / HighlightSeconds * Time.unscaledDeltaTime;
            foreach (var unit in battle.Units)
            {
                var bar = UnitBar(unit.Index);
                if (bar == null) continue;
                var slot = bar.transform.parent;
                bool big = unit.Index == actor || unit.Index == picked || hits.Contains(unit.Index);
                slot.localScale = Vector3.one * Mathf.MoveTowards(slot.localScale.x, big ? HighlightScale : 1, step);
            }
        }

        void Confirm()
        {
            var command = Command(pending.Value);
            Chosen = Picking == Shot.Enemy ? new BattleCommand(command.Actor, command.Action, target) : command;
            SetSkillsInteractable(false);
            // The shown panel (BetaTeam or AlphaTeam) stays while the action plays and the HP bars drain;
            // the next turn swaps it under black (ShowPanels). Only the buttons lock.
            pending = null;
            target = -1;
            foreach (var button in BetaTargets) button.interactable = false;
            ConfirmButton.gameObject.SetActive(false);
            AlphaEnergyBar.HideCost();
        }

        // Nothing picked: AlphaTeam shown, BetaTeam and ConfirmButton hidden, whatever the camera looks at.
        void CloseSelection()
        {
            pending = null;
            target = picked = -1;
            AlphaEnergyBar.HideCost();
            ShowPanels(Shot.Home);
        }

        // Alpha's units come first in Battle.Units, Beta's follow.
        int FirstBetaUnit()
        {
            int count = 0;
            foreach (var unit in battle.Units) if (unit.Side == Side.Player) count++;
            return count;
        }

        /// <summary>Enemy: a normal attack, or a skill whose target is not NoEnemy. A NoEnemy skill is TeamBuff when one of
        /// its effects lands on allies, SelfBuff otherwise.</summary>
        public static Shot ShotOf(Battle battle, int actor, ActionType action)
        {
            if (action == ActionType.NormalAttack) return Shot.Enemy;
            var def = battle.Units[actor].Def;
            var skill = action == ActionType.Skill1 ? def.Skill1 : def.Skill2;
            if (skill.Target != TargetKind.NoEnemy) return Shot.Enemy;
            foreach (var effect in skill.Effects)
                if (effect.Target == EffectTarget.AllAllies || effect.Target == EffectTarget.LowestHpAlly
                    || effect.Target == EffectTarget.HighestAtkAlly || effect.Target == EffectTarget.RandomAllies)
                    return Shot.TeamBuff;
            return Shot.SelfBuff;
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
                    if (e.Side == Side.Player) AlphaEnergyBar.SetEnergy((int)e.Value);
                    else BetaEnergyBar.SetEnergy((int)e.Value);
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
                    Float(e.Target, "Trượt", GrayColor);
                    return true;
                case BattleEventType.ShieldAbsorbed:
                    Float(e.Target, "Chắn " + e.Value, GrayColor);
                    return true;
                case BattleEventType.EffectResisted:
                    Float(e.Target, "Kháng", GrayColor);
                    return true;
                case BattleEventType.ActionSkipped:
                    Float(e.Unit, "Mất lượt", GrayColor);
                    return true;
                default:
                    return false;
            }
        }

        void SetHp(int unit, long value, string text, Color color)
        {
            hp[unit] = value;
            RefreshUnitBar(unit);
            Float(unit, text, color);
        }

        // The slot's icon turns gray once the bar shows 0 HP, and gets its colors back when HP returns (new battle).
        void RefreshUnitBar(int unit)
        {
            var bar = UnitBar(unit);
            if (bar != null) bar.SetHp(hp[unit], battle.Units[unit].MaxHp);
            bool alpha = battle.Units[unit].Side == Side.Player;
            var icons = alpha ? AlphaIcons : BetaIcons;
            int slot = alpha ? unit : unit - FirstBetaUnit();
            if (slot < icons.Length) icons[slot].color = hp[unit] > 0 ? Color.white : DeadColor;
        }

        // The floating text rises from the unit's own HpBar.
        void Float(int unit, string text, Color color)
        {
            var bar = UnitBar(unit);
            if (bar != null) bar.Float(text, color, FloatTemplate);
        }

        // Character bar: slot = position of the unit in its own team; null past the bars set up in the scene.
        TeamHpBar UnitBar(int unit)
        {
            bool alpha = battle.Units[unit].Side == Side.Player;
            var bars = alpha ? AlphaUnitBars : BetaUnitBars;
            int slot = alpha ? unit : unit - FirstBetaUnit();
            return slot < bars.Length ? bars[slot] : null;
        }

        /// <summary>True while an HP bar is still draining or a floating number is still flying.</summary>
        public bool Busy
        {
            get
            {
                foreach (var bar in AlphaUnitBars) if (bar.Busy) return true;
                foreach (var bar in BetaUnitBars) if (bar.Busy) return true;
                return false;
            }
        }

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

        void OnDestroy()
        {
            Time.timeScale = 1;
            foreach (var handle in skillIcons.Values)
                if (handle.IsValid()) handle.Release();
        }
    }
}
