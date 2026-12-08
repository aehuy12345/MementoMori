using System.Collections;
using TMPro;
using UnityEngine;

namespace Game.BattleScene
{
    /// <summary>Thanh máu của một nhân vật (HpBar trong witchCombatInfo):
    /// Hp nhảy ngay đến máu còn lại, HPLost đợi một chút rồi trừ dần theo sau.</summary>
    public sealed class TeamHpBar : MonoBehaviour
    {
        public RectTransform Hp, HPLost;
        [Tooltip("Tắt: máu trừ dần về bên trái (Alpha). Bật: trừ dần về bên phải (Beta).")]
        public bool DrainToRight;
        [Tooltip("Số giây HPLost đứng yên trước khi trừ dần.")]
        public float LostDelay = 0.4f;
        [Tooltip("Tốc độ HPLost trừ dần, tính theo phần của cả thanh mỗi giây.")]
        public float LostSpeed = 0.6f;

        const float FloatSeconds = 0.9f, FloatPixels = 120f;

        float ratio = 1f, lostRatio = 1f, lostWait;
        int floating; // floating texts still on screen

        /// <summary>True while HPLost is still draining or a floating text is still flying. A hidden bar is never busy.</summary>
        public bool Busy => isActiveAndEnabled && (lostRatio > ratio || floating > 0);

        // Coroutines stop when the bar hides, so their floating texts no longer count.
        void OnDisable() => floating = 0;

        void Awake()
        {
            // Image không có sprite thì không lấp theo fillAmount, nên co thanh bằng scale.x quanh mép giữ cố định.
            float edge = DrainToRight ? 1f : 0f;
            PinPivot(Hp, edge);
            PinPivot(HPLost, edge);
        }

        /// <summary>Đặt máu (máu còn lại / máu tối đa). Máu tăng thì HPLost theo ngay.</summary>
        public void SetHp(long hp, long maxHp)
        {
            ratio = maxHp > 0 ? Mathf.Clamp01((float)hp / maxHp) : 0f;
            if (ratio >= lostRatio) lostRatio = ratio;
            else lostWait = LostDelay;
            Apply(Hp, ratio);
            Apply(HPLost, lostRatio);
        }

        void Update()
        {
            if (lostRatio <= ratio) return;
            if (lostWait > 0f) { lostWait -= Time.deltaTime; return; }
            lostRatio = Mathf.MoveTowards(lostRatio, ratio, LostSpeed * Time.deltaTime);
            Apply(HPLost, lostRatio);
        }

        /// <summary>Chữ nổi (sát thương, hồi máu…) bay lên từ thanh máu rồi mờ dần. Là bản sao của `template` (để ẩn trong scene).</summary>
        public void Float(string text, Color color, TMP_Text template)
        {
            // A hidden bar (AlphaTeam off while BetaTeam shows) can't run the coroutine: no floating text.
            if (template == null || !isActiveAndEnabled) return;
            var label = Instantiate(template, transform);
            label.gameObject.SetActive(true);
            label.text = text;
            label.color = color;
            label.raycastTarget = false;
            floating++;
            StartCoroutine(FloatRoutine(label));
        }

        IEnumerator FloatRoutine(TMP_Text label)
        {
            var rect = label.rectTransform;
            var start = rect.anchoredPosition + new Vector2(Random.Range(-60f, 60f), 0f);
            var color = label.color;
            for (float t = 0f; t < FloatSeconds; t += Time.deltaTime)
            {
                float k = t / FloatSeconds;
                rect.anchoredPosition = start + Vector2.up * (FloatPixels * k);
                color.a = 1f - k * k;
                label.color = color;
                yield return null;
            }
            Destroy(label.gameObject);
            floating--;
        }

        static void Apply(RectTransform bar, float value) => bar.localScale = new Vector3(value, 1f, 1f);

        // Đổi pivot nhưng giữ thanh nằm yên chỗ cũ.
        static void PinPivot(RectTransform bar, float x)
        {
            bar.anchoredPosition += new Vector2((x - bar.pivot.x) * bar.rect.width, 0f);
            bar.pivot = new Vector2(x, bar.pivot.y);
        }
    }
}
