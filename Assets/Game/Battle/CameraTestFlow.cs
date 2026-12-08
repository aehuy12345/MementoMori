using System.Collections;
using System.Collections.Generic;
using Game.AI;
using Shared.AI;
using Shared.Combat;
using Shared.Data;
using TMPro;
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
        [Tooltip("Standee trên bục: chuyển xám khi nhân vật chết, về màu gốc khi vào trận mới.")]
        public TeamStandees Standees;
        [Header("Battle")]
        [Tooltip("UI Battle Combat: hiện trong battle, ẩn khi hết trận.")]
        public BattleCombatUI CombatUI;
        public CinemachineCamera AlphaSplit, BetaSplit;
        public Transform WitchActionAlpha, WitchActionBeta;
        [Tooltip("Phù thủy hai phe (Map → WitchAlpha / WitchBeta): hiện khi phe đó tấn công, lúc đó đội hình của phe ẩn đi.")]
        public GameObject WitchAlpha, WitchBeta;
        [Tooltip("Đường trượt chỉnh tay: knot đầu đặt tại camera Split, knot cuối là chỗ camera dừng.")]
        public SplineContainer AlphaActionSpline, BetaActionSpline;
        [Tooltip("Khi Alpha đánh vào địch: chớp đen rồi mở ra tại đây, nhìn về BetaPoint.")]
        public Transform AlphaActionPoint;
        [Tooltip("Khi Alpha dùng kĩ năng buff: chớp đen rồi mở ra tại đây, nhìn về AlphaPoint.")]
        public Transform BetaActionPoint;
        [Min(.1f)] public float ApproachSeconds = 1.5f;
        [Tooltip("Fade đen nhanh ở cuối đường trượt, rồi mở ra ở knot cuối của spline.")]
        [Min(.05f)] public float BlinkSeconds = .15f;
        [Tooltip("Thời gian dừng sau mỗi hành động để xem sát thương, tính sau khi camera đến nơi.")]
        [Min(0)] public float ActionSeconds = 1;
        [Tooltip("Khoảng cách giữa các số sát thương nổi trong cùng một hành động.")]
        [Min(0)] public float EventSeconds = .15f;
        [Header("Kết quả")]
        [Tooltip("Canvas kết quả: hiện khi hết trận, bấm ResultButton thì về Overview.")]
        public GameObject ResultCanvas;
        public TMP_Text ResultLabel;
        public Button ResultButton;
        [Header("Thời gian camera")]
        [Min(.1f)] public float SplineSeconds = 3;
        [Min(.05f)] public float FadeSeconds = .35f;
        [Min(.1f)] public float PushSeconds = 1.4f;
        [Min(0)] public float PushHoldSeconds = .4f;
        [Min(0)] public float IntroBlendSeconds = .8f;
        float black;
        Side alpha, beta;
        MasterData master;
        AiProfileSet profiles;
        bool resultClosed;

        static readonly Rect FullScreen = new Rect(0, 0, 1, 1);

        // One team's battle camera: its output, its vcam, and the hand-made spline it slides along.
        sealed class Side
        {
            public CinemachineCamera Cm;
            public Camera Output;
            public Transform SplitAim, WitchAction, Team;
            public GameObject Witch;
            public SplineContainer Path;
            public Vector3 Home;
            public bool Arrived;
            public Shot Shot; // where the camera looks during battle (only Alpha leaves Home)
        }

        static Side MakeSide(CinemachineCamera cm, Camera output, Transform splitAim, Transform witchAction, Transform team, GameObject witch, SplineContainer path) =>
            new Side
            {
                Cm = cm, Output = output, SplitAim = splitAim, WitchAction = witchAction, Team = team, Witch = witch, Path = path,
                Home = cm.transform.position,
            };

        void Awake()
        {
            alpha = MakeSide(AlphaSplit, AlphaSplitOutput, AlphaPoint, WitchActionAlpha, AlphaTeam, WitchAlpha, AlphaActionSpline);
            beta = MakeSide(BetaSplit, BetaSplitOutput, BetaPoint, WitchActionBeta, BetaTeam, WitchBeta, BetaActionSpline);
            PlaceAimPoints();
            Show(Overview);
            CharacterSelectCanvas.SetActive(true);
            CombatUI.gameObject.SetActive(false);
            ResultCanvas.SetActive(false);
            ResultButton.onClick.AddListener(() => resultClosed = true);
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

        UnitDef[] BuildTeam(IReadOnlyList<int> ids)
        {
            var defs = new UnitDef[ids.Count];
            for (var i = 0; i < defs.Length; i++) defs[i] = SampleUnits.Build(master, ids[i]);
            return defs;
        }

        // Alpha is the player's side: its units come first in Battle.Units.
        static bool IsAlpha(Battle battle, int unit) => battle.Units[unit].Side == Shared.Combat.Side.Player;

        // Shows the combat events from index `from`, spacing out the floating numbers. A dead character's standee turns gray.
        IEnumerator ShowEvents(Battle battle, int from)
        {
            int alphaCount = PlayerTeam.Ids.Count;
            for (int i = from; i < battle.Events.Count; i++)
            {
                var e = battle.Events[i];
                if (e.Type == BattleEventType.Died)
                {
                    bool isAlpha = IsAlpha(battle, e.Target);
                    Standees.SetDead(isAlpha, isAlpha ? e.Target : e.Target - alphaCount);
                }
                else if (CombatUI.Show(e)) yield return new WaitForSeconds(EventSeconds);
            }
        }

        IEnumerator Run()
        {
            if (master == null) yield return MasterDataLoader.Load(m => master = m);
            if (profiles == null) yield return AiProfileLoader.Load(p => profiles = p);
            var balance = new CombatBalance();
            var seed = (ulong)UnityEngine.Random.Range(1, int.MaxValue);
            var battle = new Battle(BuildTeam(PlayerTeam.Ids), BuildTeam(BotTeam.CharacterIds), seed, balance);
            // The team whose unit acts first in combat turn 1 (highest SPD; ties go to Alpha).
            bool alphaFirst = IsAlpha(battle, battle.ActiveUnit);
            Standees.Refresh();
            PlaceAimPoints();

            foreach (var side in new[] { alpha, beta })
            {
                side.Cm.transform.position = side.Home;
                side.Cm.Target.LookAtTarget = side.SplitAim;
                side.Arrived = false;
                side.Shot = Shot.Home;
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

            // Battle: units act in combat order (SPD); the camera switches only when the acting team changes.
            // Beta is the bot (Normal AI); Alpha uses the Auto AI (Strong) unless Auto is off.
            var alphaAi = new BattleAi(balance, seed, profiles.Strong);
            var betaAi = new BattleAi(balance, seed, profiles.Normal);
            var current = alphaFirst ? alpha : beta;
            int shown = 0;
            CombatUI.gameObject.SetActive(true);
            CombatUI.Begin(battle, PlayerTeam.Icons, BotTeam.Icons);
            while (battle.Result == BattleResult.None)
            {
                var next = IsAlpha(battle, battle.ActiveUnit) ? alpha : beta;
                CombatUI.StartTurn(battle.ActiveUnit);
                if (next != current) yield return SwitchTo(next, current, battle);
                current = next;
                if (!current.Arrived)
                {
                    yield return Approach(current, battle);
                    // Only the first team's camera slides; the other one waits at its spline end.
                    PlaceAtEnd(current == alpha ? beta : alpha);
                }
                // Until an action is picked, the camera looks at the acting team's witch.
                if (current.Shot != Shot.Home) yield return Blink(current, Shot.Home);
                // Same team, next character: only the witch standee's sprite changes.
                ShowActor(battle);
                yield return ShowEvents(battle, shown);
                shown = battle.Events.Count;

                BattleCommand command;
                if (current == alpha && !CombatUI.Auto)
                {
                    CombatUI.AskCommand();
                    // The camera blinks to the shot of the picked action (Home while nothing is picked).
                    while (!CombatUI.Auto && !CombatUI.Chosen.HasValue)
                    {
                        var wanted = CombatUI.Picking ?? Shot.Home;
                        if (wanted != alpha.Shot) yield return Blink(alpha, wanted);
                        yield return null;
                    }
                    command = CombatUI.Chosen ?? alphaAi.Choose(battle);
                }
                else command = (current == alpha ? alphaAi : betaAi).Choose(battle);

                // While Alpha's action plays, the camera stays at (or blinks to) that action's shot.
                var shot = BattleCombatUI.ShotOf(battle, command.Actor, command.Action);
                var error = battle.Submit(command);
                if (error != CommandError.None)
                    throw new System.InvalidOperationException($"Lệnh combat sai: {error}");
                if (current == alpha && shot != alpha.Shot) yield return Blink(alpha, shot);
                // Beta's action: the Alpha slots it hits grow first, then the HP drops.
                if (current == beta && CombatUI.MarkHits(shown))
                    yield return new WaitForSecondsRealtime(BattleCombatUI.HighlightSeconds);
                yield return ShowEvents(battle, shown);
                shown = battle.Events.Count;
                // Next turn only once the damage is done: ActionSeconds passed, floating numbers gone and HP bars drained.
                float end = Time.time + ActionSeconds;
                yield return new WaitUntil(() => Time.time >= end && !CombatUI.Busy);
            }

            // Result: shown over the battle until the player presses ResultButton.
            CombatUI.gameObject.SetActive(false);
            ResultLabel.text = battle.Result == BattleResult.PlayerWin ? "THẮNG" : "THUA";
            resultClosed = false;
            ResultCanvas.SetActive(true);
            yield return new WaitUntil(() => resultClosed);
            ResultCanvas.SetActive(false);
            yield return Fade(1);

            HideActors();
            AlphaSplitOutput.gameObject.SetActive(false);
            BetaSplitOutput.gameObject.SetActive(false);
            Overview.PreviousStateIsValid = false;
            yield return null;
            yield return Fade(0);
            CharacterSelectCanvas.SetActive(true);
        }

        // The acting team's witch shows the acting character on its standee and its podiums (CompBattle → Alpha / Beta) hide.
        // The other team is back on its podiums with its witch hidden.
        void ShowActor(Battle battle)
        {
            bool isAlpha = IsAlpha(battle, battle.ActiveUnit);
            int slot = isAlpha ? battle.ActiveUnit : battle.ActiveUnit - PlayerTeam.Ids.Count;
            var actor = isAlpha ? alpha : beta;
            actor.Witch.GetComponentInChildren<SpriteRenderer>(true).sprite = Standees.SpriteOf(isAlpha, slot);
            foreach (var side in new[] { alpha, beta })
            {
                side.Witch.SetActive(side == actor);
                side.Team.gameObject.SetActive(side != actor);
            }
        }

        // End of battle: both teams back on their podiums, both witches hidden.
        void HideActors()
        {
            foreach (var side in new[] { alpha, beta })
            {
                side.Witch.SetActive(false);
                side.Team.gameObject.SetActive(true);
            }
        }

        // Fades to black, swaps to the next team's output at full screen and shows its witch, fades back in.
        IEnumerator SwitchTo(Side next, Side previous, Battle battle)
        {
            yield return Fade(1);
            ShowActor(battle);
            // Back on the witch under this black, so the turn does not blink again.
            if (next.Shot != Shot.Home) PlaceAtEnd(next);
            // The panel kept up during the last action (BetaTeam) goes back to AlphaTeam under this black.
            CombatUI.ShowPanels(Shot.Home);
            previous.Output.gameObject.SetActive(false);
            next.Output.rect = FullScreen;
            next.Output.depth = 3;
            next.Output.gameObject.SetActive(true);
            next.Cm.PreviousStateIsValid = false;
            yield return null;
            yield return Fade(0);
        }

        // First turn of a team: slides along the team's hand-made spline, aiming at WitchAction.
        // A quick black blink covers the last BlinkSeconds of the slide, then opens at the spline's end
        // with the team's witch shown and its podiums hidden (swapped under black).
        IEnumerator Approach(Side side, Battle battle)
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
            PlaceAtEnd(side);
            ShowActor(battle);
            yield return null;
            yield return Fade(0, BlinkSeconds);
        }

        // Puts the camera at its spline's last knot, aiming at WitchAction, with no slide.
        static void PlaceAtEnd(Side side)
        {
            side.Cm.Target.LookAtTarget = side.WitchAction;
            side.Cm.transform.position = side.Path.EvaluatePosition(1);
            side.Cm.PreviousStateIsValid = false;
            side.Arrived = true;
            side.Shot = Shot.Home;
        }

        // Quick black blink, then opens at `shot`. Under black: Home = spline end on the witch, Enemy = AlphaActionPoint
        // on BetaPoint, buffs = BetaActionPoint on AlphaPoint with the witch alone (SelfBuff) or the podium formation
        // alone (TeamBuff); then UI Battle Combat swaps its panels to match.
        IEnumerator Blink(Side side, Shot shot)
        {
            yield return Fade(1, BlinkSeconds);
            if (shot == Shot.Home) PlaceAtEnd(side);
            else
            {
                side.Cm.transform.position = (shot == Shot.Enemy ? AlphaActionPoint : BetaActionPoint).position;
                side.Cm.Target.LookAtTarget = shot == Shot.Enemy ? BetaPoint : AlphaPoint;
                side.Cm.PreviousStateIsValid = false;
                side.Shot = shot;
            }
            side.Witch.SetActive(shot != Shot.TeamBuff);
            side.Team.gameObject.SetActive(shot == Shot.TeamBuff);
            CombatUI.ShowPanels(shot);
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
