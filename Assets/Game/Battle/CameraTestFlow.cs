using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace Game.BattleScene
{
    /// <summary>Camera flow test for ThuSetup.md: Overview → Intro → Alpha Scan → Beta Scan → Split/Push → Overview.</summary>
    public sealed class CameraTestFlow : MonoBehaviour
    {
        public CinemachineBrain Brain;
        public Transform AlphaTeam, BetaTeam;
        public Transform ArenaCenter, AlphaPoint, BetaPoint;
        public CinemachineCamera Overview, Intro, AlphaScan, BetaScan;
        public Camera AlphaSplitOutput, BetaSplitOutput;
        public Button StartButton;
        public Text StageLabel;
        [Tooltip("Speed giả lập, chưa đọc từ combat. Bằng nhau thì Alpha đi trước.")]
        public float AlphaSpeed = 100, BetaSpeed = 100;
        [Min(.1f)] public float SplineSeconds = 3;
        [Min(.05f)] public float FadeSeconds = .35f;
        [Min(.1f)] public float PushSeconds = 1.4f;
        [Min(0)] public float PushHoldSeconds = .4f;
        [Min(0)] public float IntroBlendSeconds = .8f;
        float black;
        Canvas hud;

        static readonly Rect FullScreen = new Rect(0, 0, 1, 1);

        void Awake()
        {
            // Aim points follow the team centers computed when the battle starts.
            AlphaPoint.position = TeamCenter(AlphaTeam);
            BetaPoint.position = TeamCenter(BetaTeam);
            ArenaCenter.position = (AlphaPoint.position + BetaPoint.position) * .5f;
            hud = StartButton.GetComponentInParent<Canvas>().rootCanvas;
            StartButton.onClick.AddListener(() => StartCoroutine(Run()));
            Show(Overview);
            SetStage("1. Chọn nhân vật (Overview) — bấm Start");
        }

        public static Vector3 TeamCenter(Transform team)
        {
            var sum = Vector3.zero; int count = 0;
            foreach (Transform unit in team)
            {
                if (!unit.gameObject.activeInHierarchy) continue;
                var renderers = unit.GetComponentsInChildren<Renderer>();
                var bounds = new Bounds(unit.position, Vector3.zero);
                if (renderers.Length > 0) { bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds); }
                sum += bounds.center; count++;
            }
            return count > 0 ? sum / count : team.position;
        }

        void SetStage(string text) { if (StageLabel != null) StageLabel.text = text; }

        // The live shot has Priority 20, the rest 0. Spline shots stay disabled unless live.
        void Show(CinemachineCamera live)
        {
            foreach (var cm in new[] { Overview, Intro, AlphaScan, BetaScan })
            {
                cm.Priority = new PrioritySettings { Enabled = true, Value = cm == live ? 20 : 0 };
                if (cm != Overview) cm.gameObject.SetActive(cm == live);
            }
        }

        void Blend(CinemachineBlendDefinition.Styles style, float seconds) =>
            Brain.DefaultBlend = new CinemachineBlendDefinition(style, seconds);

        IEnumerator Fade(float to)
        {
            float from = black;
            for (float t = 0; t < FadeSeconds; t += Time.unscaledDeltaTime)
            { black = Mathf.Lerp(from, to, t / FadeSeconds); yield return null; }
            black = to;
        }

        // Pushes the dolly 0→1 and fades out during the last FadeSeconds of the spline.
        IEnumerator RunSpline(CinemachineCamera cm)
        {
            var dolly = cm.GetComponent<CinemachineSplineDolly>();
            float fadeStart = Mathf.Max(0, SplineSeconds - FadeSeconds);
            for (float t = 0; t < SplineSeconds; t += Time.unscaledDeltaTime)
            {
                dolly.CameraPosition = Mathf.SmoothStep(0, 1, t / SplineSeconds);
                if (t >= fadeStart) black = Mathf.Clamp01((t - fadeStart) / FadeSeconds);
                yield return null;
            }
            dolly.CameraPosition = 1;
            black = 1;
        }

        IEnumerator CutUnderBlack(CinemachineCamera cm)
        {
            Blend(CinemachineBlendDefinition.Styles.Cut, 0);
            cm.GetComponent<CinemachineSplineDolly>().CameraPosition = 0;
            Show(cm);
            cm.PreviousStateIsValid = false;
            yield return null;
            yield return Fade(0);
        }

        IEnumerator Run()
        {
            StartButton.interactable = false;

            SetStage("2. Intro");
            Intro.GetComponent<CinemachineSplineDolly>().CameraPosition = 0;
            Blend(CinemachineBlendDefinition.Styles.EaseInOut, IntroBlendSeconds);
            Show(Intro);
            yield return RunSpline(Intro);

            SetStage("3. Quét đội Alpha");
            yield return CutUnderBlack(AlphaScan);
            yield return RunSpline(AlphaScan);

            SetStage("4. Quét đội Beta");
            yield return CutUnderBlack(BetaScan);
            yield return RunSpline(BetaScan);

            SetStage("5. Chia màn hình");
            Show(Overview);
            AlphaSplitOutput.rect = new Rect(0, .3f, .5f, .7f);
            BetaSplitOutput.rect = new Rect(.5f, .3f, .5f, .7f);
            AlphaSplitOutput.gameObject.SetActive(true);
            BetaSplitOutput.gameObject.SetActive(true);
            yield return null;
            yield return Fade(0);
            // Only the faster team's half pushes; ties go to Alpha.
            bool alphaFaster = AlphaSpeed >= BetaSpeed;
            yield return Push(alphaFaster ? AlphaSplitOutput : BetaSplitOutput, alphaFaster ? BetaSplitOutput : AlphaSplitOutput);
            yield return Fade(1);

            SetStage("6. Trong trận (Overview) — bấm Start để chạy lại");
            AlphaSplitOutput.gameObject.SetActive(false);
            BetaSplitOutput.gameObject.SetActive(false);
            hud.enabled = true;
            Overview.PreviousStateIsValid = false;
            yield return null;
            yield return Fade(0);
            StartButton.interactable = true;
        }

        IEnumerator Push(Camera front, Camera back)
        {
            front.depth = 3; back.depth = 2;
            Rect from = front.rect;
            for (float t = 0; t < PushSeconds; t += Time.unscaledDeltaTime)
            {
                float f = Mathf.SmoothStep(0, 1, t / PushSeconds);
                front.rect = new Rect(Mathf.Lerp(from.x, FullScreen.x, f), Mathf.Lerp(from.y, FullScreen.y, f),
                    Mathf.Lerp(from.width, FullScreen.width, f), Mathf.Lerp(from.height, FullScreen.height, f));
                yield return null;
            }
            // The front half now covers the whole screen, HUD area included.
            front.rect = FullScreen;
            back.gameObject.SetActive(false);
            hud.enabled = false;
            yield return new WaitForSecondsRealtime(PushHoldSeconds);
        }

        // Black covers the top 70% while the HUD is shown, the whole screen while it is hidden.
        void OnGUI()
        {
            if (black <= 0) return;
            var previous = GUI.color;
            GUI.depth = -1000;
            GUI.color = new Color(0, 0, 0, black);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height * (hud.enabled ? .7f : 1)), Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
