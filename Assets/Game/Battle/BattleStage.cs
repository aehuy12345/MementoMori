using Shared.Combat;
using UnityEngine;

namespace Game.BattleScene
{
    /// <summary>Một nhân vật trong sân: billboard, bóng và vòng sáng. Chỉ để hiển thị.</summary>
    public sealed class UnitView
    {
        public Transform Root;
        public SpriteRenderer Body;
        public SpriteRenderer Shadow;
        public SpriteRenderer Ring;
        public Vector3 Home;
        public Vector3 Head => Root.position + Vector3.up * 2.3f;
    }

    /// <summary>Sân đấu: sàn, hai hàng dọc 5 ô. Thứ tự ô khớp Battle.FrontTargets (ô i của phe này đối diện ô i của phe kia).</summary>
    public sealed class BattleStage : MonoBehaviour
    {
        const float ColumnX = 3.5f;
        const float SlotSpacing = 1.7f;
        const int SlotsPerSide = 5;

        Camera _camera;
        UnitView[] _views;

        public UnitView this[int unit] => _views[unit];
        public int Count => _views.Length;

        public static BattleStage Create(Battle battle, Camera camera)
        {
            var stage = new GameObject("BattleStage").AddComponent<BattleStage>();
            stage._camera = camera;
            stage.BuildFloor();
            stage._views = new UnitView[battle.Units.Count];
            foreach (var unit in battle.Units)
                stage._views[unit.Index] = stage.BuildUnit(unit);
            return stage;
        }

        void BuildFloor()
        {
            var floor = new GameObject("Floor").AddComponent<SpriteRenderer>();
            floor.sprite = BattleVisuals.Disc;
            floor.color = new Color(0.2f, 0.24f, 0.2f);
            floor.sortingOrder = 0;
            floor.transform.SetParent(transform);
            floor.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            floor.transform.localScale = new Vector3(14f, 14f, 1f);
        }

        UnitView BuildUnit(BattleUnit unit)
        {
            int slot = unit.Index % SlotsPerSide;
            var home = new Vector3(unit.Side == Side.Player ? -ColumnX : ColumnX, 0f, (2 - slot) * SlotSpacing);

            var view = new UnitView { Home = home };
            view.Root = new GameObject($"Unit {unit.Index} (#{unit.Def.CharacterId})").transform;
            view.Root.SetParent(transform);
            view.Root.position = home;

            view.Shadow = Sprite("Shadow", view.Root, BattleVisuals.Disc, new Color(0f, 0f, 0f, 0.45f), 1, new Vector3(1.3f, 1.3f, 1f));
            view.Shadow.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            view.Shadow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            view.Ring = Sprite("Ring", view.Root, BattleVisuals.Ring, new Color(1f, 0.95f, 0.5f), 2, new Vector3(1.9f, 1.9f, 1f));
            view.Ring.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            view.Ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            view.Ring.enabled = false;

            view.Body = Sprite("Body", view.Root, BattleVisuals.Body, BattleVisuals.ElementColor(unit.Def.Element), 3, new Vector3(1.1f, 2f, 1f));
            return view;
        }

        static SpriteRenderer Sprite(string name, Transform parent, Sprite sprite, Color color, int order, Vector3 scale)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.localScale = scale;
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        // Billboard luôn quay về camera đang hiển thị (kể cả lúc chuyển camera).
        void LateUpdate()
        {
            var rotation = _camera.transform.rotation;
            foreach (var view in _views)
                view.Body.transform.rotation = rotation;
        }
    }
}
