using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Splines;
using UnityEngine.UI;

namespace Game.BattleScene
{
    /// <summary>Camera flow test for SetupCamera.md: Overview → Intro → Alpha Scan → Beta Scan → Split/Push → Battle turns → Overview.</summary>
    public sealed class CameraTestFlow : MonoBehaviour
    {
        public CinemachineBrain Brain;
        public Transform AlphaTeam, BetaTeam;
        public Transform ArenaCenter, AlphaPoint, BetaPoint;
        public CinemachineCamera Overview, Intro, AlphaScan, BetaScan;
        public Camera AlphaSplitOutput, BetaSplitOutput;
        [Header("Battle")]
        public CinemachineCamera AlphaSplit, BetaSplit;
        public Transform WitchActionAlpha, WitchActionBeta;
        public Transform WitchActionAlphaCamEnd, WitchActionBetaCamEnd;
        [Min(.1f)] public float ApproachSeconds = 1.5f;
        [Tooltip("Fade đen nhanh ở cuối đường trượt, rồi mở ra ở CamEnd.")]
        [Min(.05f)] public float BlinkSeconds = .15f;
        [Min(.1f)] public float TurnSeconds = 3;
        [Tooltip("Số lượt giả lập, xong thì quay về Overview.")]
        [Min(1)] public int BattleTurns = 6;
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
        Side alpha, beta;

        static readonly Rect FullScreen = new Rect(0, 0, 1, 1);

        // One team's battle camera: its output, its vcam, and the spline built at runtime to reach CamEnd.
        sealed class Side
        {
            public CinemachineCamera Cm;
            public Camera Output;
            public Transform SplitAim, WitchAction, CamEnd;
            public SplineContainer Path;
            public Vector3 Home;
            public bool Arrived;
        }

        static Side MakeSide(CinemachineCamera cm, Camera output, Transform splitAim, Transform witchAction, Transform camEnd, string pathName) =>
            new Side
            {
                Cm = cm, Output = output, SplitAim = splitAim, WitchAction = witchAction, CamEnd = camEnd,
                // Kept at the world origin so knots in local space are world positions.
                Path = new GameObject(pathName).AddComponent<SplineContainer>(),
                Home = cm.transform.position,
            };

        void Awake()
        {
            alpha = MakeSide(AlphaSplit, AlphaSplitOutput, AlphaPoint, WitchActionAlpha, WitchActionAlphaCamEnd, "Alpha ActionSpline");
            beta = MakeSide(BetaSplit, BetaSplitOutput, BetaPoint, WitchActionBeta, WitchActionBetaCamEnd, "Beta ActionSpline");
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

        IEnumerator Fade(float to) => Fade(to, FadeSeconds);

        IEnumerator Fade(float to, float seconds)
        {
            float from = black;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            { black = Mathf.Lerp(from, to, t / seconds); yield return null; }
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
            foreach (var side in new[] { alpha, beta })
            {
                side.Cm.transform.position = side.Home;
                side.Cm.Target.LookAtTarget = side.SplitAim;
                side.Arrived = false;
            }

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

            // Battle: the pushed team goes first, then the teams alternate.
            var current = alphaFaster ? alpha : beta;
            for (int turn = 1; turn <= BattleTurns; turn++)
            {
                var other = current == alpha ? beta : alpha;
                if (turn > 1) yield return SwitchTo(current, other);
                if (!current.Arrived) yield return Approach(current);
                yield return new WaitForSecondsRealtime(TurnSeconds);
                current = other;
            }
            yield return Fade(1);

            SetStage("7. Hết lượt thử (Overview) — bấm Start để chạy lại");
            AlphaSplitOutput.gameObject.SetActive(false);
            BetaSplitOutput.gameObject.SetActive(false);
            hud.enabled = true;
            Overview.PreviousStateIsValid = false;
            yield return null;
            yield return Fade(0);
            StartButton.interactable = true;
        }

        // Fades to black, swaps to the next team's output at full screen, fades back in.
        IEnumerator SwitchTo(Side next, Side previous)
        {
            yield return Fade(1);
            previous.Output.gameObject.SetActive(false);
            next.Output.rect = FullScreen;
            next.Output.depth = 3;
            next.Output.gameObject.SetActive(true);
            next.Cm.PreviousStateIsValid = false;
            yield return null;
            yield return Fade(0);
        }

        // First turn of a team: a 2-knot spline from where the vcam stands to CamEnd, aiming at WitchAction.
        // A quick black blink covers the last BlinkSeconds of the slide, then opens at CamEnd.
        IEnumerator Approach(Side side)
        {
            side.Cm.Target.LookAtTarget = side.WitchAction;
            var spline = side.Path.Spline;
            spline.Clear();
            spline.Add(new BezierKnot(side.Cm.transform.position));
            spline.Add(new BezierKnot(side.CamEnd.position));
            float blinkStart = Mathf.Max(0, ApproachSeconds - BlinkSeconds);
            for (float t = 0; t < ApproachSeconds; t += Time.unscaledDeltaTime)
            {
                side.Cm.transform.position = side.Path.EvaluatePosition(Mathf.SmoothStep(0, 1, t / ApproachSeconds));
                if (t >= blinkStart) black = Mathf.Clamp01((t - blinkStart) / BlinkSeconds);
                yield return null;
            }
            black = 1;
            side.Cm.transform.position = side.CamEnd.position;
            side.Cm.PreviousStateIsValid = false;
            side.Arrived = true;
            yield return null;
            yield return Fade(0, BlinkSeconds);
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
