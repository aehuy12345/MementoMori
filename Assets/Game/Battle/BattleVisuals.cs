using Shared.Combat;
using UnityEngine;

namespace Game.BattleScene
{
    /// <summary>Sprite và font tạo bằng code cho placeholder, chưa có asset thật.</summary>
    public static class BattleVisuals
    {
        static Sprite _body, _disc, _ring;
        static Font _font;

        public static Font Font => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>Hình chữ nhật 1x1 đơn vị, gốc ở chân.</summary>
        public static Sprite Body => _body != null ? _body : (_body = Make(4, new Vector2(0.5f, 0f), (x, y, r) => 1f));

        /// <summary>Đĩa đường kính 1 đơn vị, dùng làm bóng.</summary>
        public static Sprite Disc => _disc != null ? _disc : (_disc = Make(64, new Vector2(0.5f, 0.5f), (x, y, r) => r <= 0.5f ? 1f : 0f));

        /// <summary>Vòng đường kính 1 đơn vị, dùng làm vòng sáng dưới chân.</summary>
        public static Sprite Ring => _ring != null ? _ring : (_ring = Make(64, new Vector2(0.5f, 0.5f), (x, y, r) => r <= 0.5f && r >= 0.4f ? 1f : 0f));

        public static Color ElementColor(Element element)
        {
            switch (element)
            {
                case Element.Azure: return new Color(0.3f, 0.55f, 1f);
                case Element.Crimson: return new Color(0.95f, 0.3f, 0.3f);
                case Element.Emerald: return new Color(0.35f, 0.85f, 0.4f);
                case Element.Amber: return new Color(0.95f, 0.75f, 0.25f);
                case Element.Radiance: return new Color(0.95f, 0.95f, 0.7f);
                default: return new Color(0.7f, 0.4f, 0.9f);
            }
        }

        // alpha(x, y, r): x, y trong [-0.5, 0.5], r là khoảng cách tới tâm.
        static Sprite Make(int size, Vector2 pivot, System.Func<float, float, float, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                float x = (px + 0.5f) / size - 0.5f;
                float y = (py + 0.5f) / size - 0.5f;
                tex.SetPixel(px, py, new Color(1, 1, 1, alpha(x, y, Mathf.Sqrt(x * x + y * y))));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), pivot, size);
        }
    }
}
