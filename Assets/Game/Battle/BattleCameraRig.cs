using Unity.Cinemachine;
using UnityEngine;

namespace Game.BattleScene
{
    /// <summary>1 Camera + CinemachineBrain và 2 CinemachineCamera cố định (2.5D, 3D). Chuyển bằng Priority.</summary>
    public sealed class BattleCameraRig
    {
        public enum Mode { TwoPointFiveD = 0, ThreeD = 1 }

        const string PrefKey = "battle.cameraMode";
        const float BlendSeconds = 0.6f;
        static readonly Vector3 LookAt = new Vector3(0f, 0.8f, 0f);

        readonly CinemachineCamera _cam25;
        readonly CinemachineCamera _cam3d;
        float _blendEnd;

        public Camera Camera { get; }
        public Mode Current { get; private set; }

        public BattleCameraRig()
        {
            var main = new GameObject("Main Camera");
            main.tag = "MainCamera";
            Camera = main.AddComponent<Camera>();
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f);
            Camera.rect = new Rect(0f, 0.3f, 1f, 0.7f); // Sân chiếm 70% trên, 30% dưới để trống cho thẻ sau.
            main.AddComponent<AudioListener>();
            var brain = main.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, BlendSeconds);

            _cam25 = MakeCamera("CM 2.5D", new Vector3(0f, 9f, -8.5f), 38f);
            _cam3d = MakeCamera("CM 3D", new Vector3(-9f, 8f, -9f), 45f);

            Current = (Mode)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, (int)Mode.TwoPointFiveD), 0, 1);
            Apply(); // Chưa có camera nào đang live nên lần đầu là cắt thẳng, không chuyển.
        }

        public bool IsBlending => Time.unscaledTime < _blendEnd;

        /// <summary>Đổi chế độ. Đang chuyển thì bỏ qua, trả false.</summary>
        public bool Toggle()
        {
            if (IsBlending)
                return false;
            Current = Current == Mode.TwoPointFiveD ? Mode.ThreeD : Mode.TwoPointFiveD;
            PlayerPrefs.SetInt(PrefKey, (int)Current);
            _blendEnd = Time.unscaledTime + BlendSeconds;
            Apply();
            return true;
        }

        void Apply()
        {
            _cam25.Priority = new PrioritySettings { Enabled = true, Value = Current == Mode.TwoPointFiveD ? 20 : 10 };
            _cam3d.Priority = new PrioritySettings { Enabled = true, Value = Current == Mode.ThreeD ? 20 : 10 };
        }

        static CinemachineCamera MakeCamera(string name, Vector3 position, float fov)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation(LookAt - position);
            var cam = go.AddComponent<CinemachineCamera>();
            cam.Lens.FieldOfView = fov;
            return cam;
        }
    }
}
