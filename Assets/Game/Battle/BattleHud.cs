using System;
using System.Collections;
using Shared.Combat;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.BattleScene
{
    /// <summary>UI uGUI dựng bằng code: chữ lượt, nút camera, thanh máu, chữ nổi, lớp phủ kết quả.</summary>
    public sealed class BattleHud : MonoBehaviour
    {
        const float FloatSeconds = 0.9f;
        const float FloatPixels = 90f;

        RectTransform _canvasRect;
        Text _turn;
        Text _cameraLabel;
        GameObject _overlay;
        Text _overlayTitle;
        Text _overlayTurns;
        Camera _camera;
        BattleStage _stage;
        Bar[] _bars;

        sealed class Bar
        {
            public RectTransform Root;
            public Image Fill;
            public long Max;
        }

        public static BattleHud Create(Camera camera, BattleStage stage, Battle battle, Action onCameraButton, Action onReplay)
        {
            var hud = new GameObject("BattleHud").AddComponent<BattleHud>();
            hud.Build(camera, stage, battle, onCameraButton, onReplay);
            return hud;
        }

        void Build(Camera camera, BattleStage stage, Battle battle, Action onCameraButton, Action onReplay)
        {
            _camera = camera;
            _stage = stage;

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            _canvasRect = (RectTransform)transform;

            _bars = new Bar[battle.Units.Count];
            foreach (var unit in battle.Units)
                _bars[unit.Index] = MakeBar(unit.Def.CharacterId, unit.MaxHp);

            // Container vùng an toàn: chữ lượt và nút camera nằm trong đây.
            var safeRect = NewRect("SafeArea", transform);
            var safe = Screen.safeArea;
            safeRect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            safeRect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            safeRect.offsetMin = safeRect.offsetMax = Vector2.zero;

            _turn = NewText("Turn", safeRect, "", 56, TextAnchor.UpperLeft, Color.white);
            Anchor(_turn.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(400, 80));
            _turn.raycastTarget = false;

            var button = NewRect("CameraButton", safeRect);
            Anchor(button, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(160, 96));
            button.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            button.gameObject.AddComponent<Button>().onClick.AddListener(() => onCameraButton());
            _cameraLabel = NewText("Label", button, "", 44, TextAnchor.MiddleCenter, Color.white);
            Stretch(_cameraLabel.rectTransform);
            _cameraLabel.raycastTarget = false;

            BuildOverlay(onReplay);
        }

        Bar MakeBar(int characterId, long max)
        {
            var root = NewRect("Bar", transform);
            root.sizeDelta = new Vector2(130f, 14f);
            var back = root.gameObject.AddComponent<Image>();
            back.color = new Color(0f, 0f, 0f, 0.7f);
            back.raycastTarget = false;
            var fill = NewRect("Fill", root).gameObject.AddComponent<Image>();
            fill.color = new Color(0.3f, 0.85f, 0.35f);
            fill.raycastTarget = false;
            Stretch(fill.rectTransform);
            // Image không có sprite thì không lấp theo fillAmount, nên đổi độ rộng bằng anchorMax.
            var label = NewText("Id", root, "#" + characterId, 26, TextAnchor.LowerCenter, Color.white);
            Anchor(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0, 2), new Vector2(130, 30));
            label.raycastTarget = false;
            return new Bar { Root = root, Fill = fill, Max = max };
        }

        void BuildOverlay(Action onReplay)
        {
            var panel = NewRect("ResultOverlay", transform);
            Stretch(panel);
            panel.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
            _overlay = panel.gameObject;
            _overlayTitle = NewText("Title", panel, "", 140, TextAnchor.MiddleCenter, Color.white);
            Anchor(_overlayTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1000, 200));
            _overlayTitle.raycastTarget = false;
            _overlayTurns = NewText("Turns", panel, "", 56, TextAnchor.MiddleCenter, Color.white);
            Anchor(_overlayTurns.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1000, 90));
            _overlayTurns.raycastTarget = false;
            var button = NewRect("Replay", panel);
            Anchor(button, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -160), new Vector2(360, 110));
            button.gameObject.AddComponent<Image>().color = new Color(0.2f, 0.4f, 0.8f);
            button.gameObject.AddComponent<Button>().onClick.AddListener(() => onReplay());
            var label = NewText("Label", button, "Chơi lại", 52, TextAnchor.MiddleCenter, Color.white);
            Stretch(label.rectTransform);
            label.raycastTarget = false;
            _overlay.SetActive(false);
        }

        public void SetTurn(int turn) => _turn.text = "Lượt " + turn;

        public void SetCameraLabel(string mode) => _cameraLabel.text = mode;

        /// <summary>Cập nhật thanh máu từ TargetHp của sự kiện, không đọc Units[i].Hp.</summary>
        public void SetHp(int unit, long hp)
        {
            var bar = _bars[unit];
            bar.Fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)hp / bar.Max), 1f);
        }

        public void HideBar(int unit) => _bars[unit].Root.gameObject.SetActive(false);

        public void ShowResult(bool win, int turns)
        {
            _overlayTitle.text = win ? "THẮNG" : "THUA";
            _overlayTurns.text = "Số lượt: " + turns;
            _overlay.SetActive(true);
        }

        /// <summary>Chữ nổi tại một điểm trong thế giới, bay lên rồi mờ dần. Chạy độc lập, không chặn phát lại.</summary>
        public void Float(Vector3 world, string text, Color color, int size)
        {
            var label = NewText("Float", transform, text, size, TextAnchor.MiddleCenter, color);
            label.raycastTarget = false;
            label.rectTransform.sizeDelta = new Vector2(500f, 120f);
            StartCoroutine(FloatRoutine(label, ToCanvas(world)));
        }

        IEnumerator FloatRoutine(Text label, Vector2 start)
        {
            for (float t = 0f; t < FloatSeconds; t += Time.deltaTime)
            {
                float k = t / FloatSeconds;
                label.rectTransform.anchoredPosition = start + Vector2.up * (FloatPixels * k);
                var c = label.color;
                c.a = 1f - k * k;
                label.color = c;
                yield return null;
            }
            Destroy(label.gameObject);
        }

        void LateUpdate()
        {
            for (int i = 0; i < _bars.Length; i++)
                if (_bars[i].Root.gameObject.activeSelf)
                    _bars[i].Root.anchoredPosition = ToCanvas(_stage[i].Head);
        }

        Vector2 ToCanvas(Vector3 world)
        {
            var screen = _camera.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out var local);
            return local;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            return rect;
        }

        static Text NewText(string name, Transform parent, string text, int size, TextAnchor anchor, Color color)
        {
            var label = NewRect(name, parent).gameObject.AddComponent<Text>();
            label.font = BattleVisuals.Font;
            label.text = text;
            label.fontSize = size;
            label.alignment = anchor;
            label.color = color;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        static void Anchor(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
