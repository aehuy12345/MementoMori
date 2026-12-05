using System.Collections;
using System.Collections.Generic;
using Shared.Combat;
using Shared.Data;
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
        [Header("Chọn nhân vật")]
        [Tooltip("Canvas hiện ở CM Overview, ẩn khi luồng camera chạy.")]
        public GameObject CharacterSelectCanvas;
        public Button StartButton;
        [Tooltip("Đội Alpha (người chơi chọn) và đội Beta (bot), dùng để tìm nhân vật đi đầu theo combat.")]
        public PlayerTeam PlayerTeam;
        public BotTeam BotTeam;
        [Header("Battle")]
        [Tooltip("BattleCanvas: hiện trong battle, ẩn khi hết lượt thử.")]
        public BattleCombatUI CombatUI;
        public CinemachineCamera AlphaSplit, BetaSplit;
        public Transform WitchActionAlpha, WitchActionBeta;
        [Tooltip("Đường trượt chỉnh tay: knot đầu đặt tại camera Split, knot cuối là chỗ camera dừng.")]
        public SplineContainer AlphaActionSpline, BetaActionSpline;
        [Min(.1f)] public float ApproachSeconds = 1.5f;
        [Tooltip("Fade đen nhanh ở cuối đường trượt, rồi mở ra ở knot cuối của spline.")]
        [Min(.05f)] public float BlinkSeconds = .15f;
        [Min(.1f)] public float TurnSeconds = 3;
        [Tooltip("Số lượt giả lập, xong thì quay về Overview.")]
        [Min(1)] public int BattleTurns = 6;
        [Min(.1f)] public float SplineSeconds = 3;
        [Min(.05f)] public float FadeSeconds = .35f;
        [Min(.1f)] public float PushSeconds = 1.4f;
        [Min(0)] public float PushHoldSeconds = .4f;
        [Min(0)] public float IntroBlendSeconds = .8f;
        float black;
        Side alpha, beta;
        MasterData master;

        static readonly Rect FullScreen = new Rect(0, 0, 1, 1);

        // One team's battle camera: its output, its vcam, and the hand-made spline it slides along.
        sealed class Side
        {
            public CinemachineCamera Cm;
            public Camera Output;
            public Transform SplitAim, WitchAction;
            public SplineContainer Path;
            public Vector3 Home;
            public bool Arrived;
        }

        static Side MakeSide(CinemachineCamera cm, Camera output, Transform splitAim, Transform witchAction, SplineContainer path) =>
            new Side
            {
                Cm = cm, Output = output, SplitAim = splitAim, WitchAction = witchAction, Path = path,
                Home = cm.transform.position,
            };

        void Awake()
        {
            alpha = MakeSide(AlphaSplit, AlphaSplitOutput, AlphaPoint, WitchActionAlpha, AlphaActionSpline);
            beta = MakeSide(BetaSplit, BetaSplitOutput, BetaPoint, WitchActionBeta, BetaActionSpline);
            PlaceAimPoints();
            Show(Overview);
            CharacterSelectCanvas.SetActive(true);
            CombatUI.gameObject.SetActive(false);
            // Combat needs at least one character per team.
            StartButton.interactable = false;
            PlayerTeam.Changed += () => StartButton.interactable = PlayerTeam.Ids.Count > 0;
            StartButton.onClick.AddListener(() =>
            {
                CharacterSelectCanvas.SetActive(false);
                StartCoroutine(Run());
            });
        }

        // Aim points follow the team centers; podiums without a character are hidden, so this runs again when the battle starts.
        void PlaceAimPoints()
        {
            AlphaPoint.position = TeamCenter(AlphaTeam);
            BetaPoint.position = TeamCenter(BetaTeam);
            ArenaCenter.position = (AlphaPoint.position + BetaPoint.position) * .5f;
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
            for (float t = 0; t < seconds; t += Time.deltaTime)
            { black = Mathf.Lerp(from, to, t / seconds); yield return null; }
            black = to;
        }

        // Pushes the dolly 0→1 and fades out during the last FadeSeconds of the spline.
        IEnumerator RunSpline(CinemachineCamera cm)
        {
            var dolly = cm.GetComponent<CinemachineSplineDolly>();
            float fadeStart = Mathf.Max(0, SplineSeconds - FadeSeconds);
            for (float t = 0; t < SplineSeconds; t += Time.deltaTime)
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

        // The team whose unit acts first in combat turn 1 (highest SPD; ties go to Alpha).
        static bool AlphaActsFirst(MasterData master, IReadOnlyList<int> alphaIds, int[] betaIds)
        {
            UnitDef[] Build(IReadOnlyList<int> ids)
            {
                var defs = new UnitDef[ids.Count];
                for (var i = 0; i < defs.Length; i++) defs[i] = SampleUnits.Build(master, ids[i]);
                return defs;
            }
            var battle = new Battle(Build(alphaIds), Build(betaIds), 1, new CombatBalance());
            return battle.Units[battle.ActiveUnit].Side == Shared.Combat.Side.Player;
        }

        IEnumerator Run()
        {
            if (master == null) yield return BattleSceneController.LoadMaster(m => master = m);
            bool alphaFirst = AlphaActsFirst(master, PlayerTeam.Ids, BotTeam.CharacterIds);
            PlaceAimPoints();

            foreach (var side in new[] { alpha, beta })
            {
                side.Cm.transform.position = side.Home;
                side.Cm.Target.LookAtTarget = side.SplitAim;
                side.Arrived = false;
            }

            Intro.GetComponent<CinemachineSplineDolly>().CameraPosition = 0;
            Blend(CinemachineBlendDefinition.Styles.EaseInOut, IntroBlendSeconds);
            Show(Intro);
            yield return RunSpline(Intro);

            // Each scan shows only its own team (swapped under black); both come back for the split screen.
            BetaTeam.gameObject.SetActive(false);
            yield return CutUnderBlack(AlphaScan);
            yield return RunSpline(AlphaScan);

            AlphaTeam.gameObject.SetActive(false);
            BetaTeam.gameObject.SetActive(true);
            yield return CutUnderBlack(BetaScan);
            yield return RunSpline(BetaScan);

            AlphaTeam.gameObject.SetActive(true);
            Show(Overview);
            AlphaSplitOutput.rect = new Rect(0, 0, .5f, 1);
            BetaSplitOutput.rect = new Rect(.5f, 0, .5f, 1);
            AlphaSplitOutput.gameObject.SetActive(true);
            BetaSplitOutput.gameObject.SetActive(true);
            yield return null;
            yield return Fade(0);
            // Only the half of the team that acts first in combat pushes.
            yield return Push(alphaFirst ? AlphaSplitOutput : BetaSplitOutput, alphaFirst ? BetaSplitOutput : AlphaSplitOutput);

            // Battle: the pushed team goes first, then the teams alternate.
            var current = alphaFirst ? alpha : beta;
            CombatUI.gameObject.SetActive(true);
            for (int turn = 1; turn <= BattleTurns; turn++)
            {
                var other = current == alpha ? beta : alpha;
                if (turn > 1) yield return SwitchTo(current, other);
                CombatUI.SetSkillsInteractable(current == alpha);
                if (!current.Arrived) yield return Approach(current);
                yield return new WaitForSeconds(TurnSeconds);
                current = other;
            }
            yield return Fade(1);
            CombatUI.gameObject.SetActive(false);

            AlphaSplitOutput.gameObject.SetActive(false);
            BetaSplitOutput.gameObject.SetActive(false);
            Overview.PreviousStateIsValid = false;
            yield return null;
            yield return Fade(0);
            CharacterSelectCanvas.SetActive(true);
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

        // First turn of a team: slides along the team's hand-made spline, aiming at WitchAction.
        // A quick black blink covers the last BlinkSeconds of the slide, then opens at the spline's end.
        IEnumerator Approach(Side side)
        {
            side.Cm.Target.LookAtTarget = side.WitchAction;
            float blinkStart = Mathf.Max(0, ApproachSeconds - BlinkSeconds);
            for (float t = 0; t < ApproachSeconds; t += Time.deltaTime)
            {
                side.Cm.transform.position = side.Path.EvaluatePosition(Mathf.SmoothStep(0, 1, t / ApproachSeconds));
                if (t >= blinkStart) black = Mathf.Clamp01((t - blinkStart) / BlinkSeconds);
                yield return null;
            }
            black = 1;
            side.Cm.transform.position = side.Path.EvaluatePosition(1);
            side.Cm.PreviousStateIsValid = false;
            side.Arrived = true;
            yield return null;
            yield return Fade(0, BlinkSeconds);
        }

        IEnumerator Push(Camera front, Camera back)
        {
            front.depth = 3; back.depth = 2;
            Rect from = front.rect;
            for (float t = 0; t < PushSeconds; t += Time.deltaTime)
            {
                float f = Mathf.SmoothStep(0, 1, t / PushSeconds);
                front.rect = new Rect(Mathf.Lerp(from.x, FullScreen.x, f), Mathf.Lerp(from.y, FullScreen.y, f),
                    Mathf.Lerp(from.width, FullScreen.width, f), Mathf.Lerp(from.height, FullScreen.height, f));
                yield return null;
            }
            front.rect = FullScreen;
            back.gameObject.SetActive(false);
            yield return new WaitForSeconds(PushHoldSeconds);
        }

        // Black fade over the whole screen.
        void OnGUI()
        {
            if (black <= 0) return;
            var previous = GUI.color;
            GUI.depth = -1000;
            GUI.color = new Color(0, 0, 0, black);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
