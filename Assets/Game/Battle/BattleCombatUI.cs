using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.BattleScene
{
    /// <summary>UI Battle Combat: attack + 2 skill buttons (only usable on Alpha's turn), and a hamburger menu that drops down x1/x2 speed, settings and auto.</summary>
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

        bool auto;

        void Awake()
        {
            // Combat is not wired into the scene yet, so the action buttons only log.
            AttackButton.onClick.AddListener(() => Debug.Log("[BattleCombatUI] Đánh thường"));
            Skill1Button.onClick.AddListener(() => Debug.Log("[BattleCombatUI] Kĩ năng 1"));
            Skill2Button.onClick.AddListener(() => Debug.Log("[BattleCombatUI] Kĩ năng 2"));
            SettingButton.onClick.AddListener(() => Debug.Log("[BattleCombatUI] Cài đặt"));
            MenuButton.onClick.AddListener(() => MenuDropdown.SetActive(!MenuDropdown.activeSelf));
            MenuDropdown.SetActive(false);
            SpeedButton.onClick.AddListener(() => SetSpeed(Time.timeScale > 1 ? 1 : 2));
            SetSpeed(Time.timeScale > 1 ? 2 : 1);
            AutoButton.onClick.AddListener(() => SetAuto(!auto));
            SetAuto(false);
        }

        void SetSpeed(float speed)
        {
            Time.timeScale = speed;
            SpeedLabel.text = speed > 1 ? "x2" : "x1";
        }

        void SetAuto(bool on)
        {
            auto = on;
            AutoLabel.text = on ? "Auto: Bật" : "Auto: Tắt";
            Debug.Log("[BattleCombatUI] " + AutoLabel.text);
        }

        /// <summary>Attack and skills are usable only on Alpha's (the player's) turn.</summary>
        public void SetSkillsInteractable(bool interactable)
        {
            AttackButton.interactable = interactable;
            Skill1Button.interactable = interactable;
            Skill2Button.interactable = interactable;
        }

        void OnDestroy() => Time.timeScale = 1;
    }
}
