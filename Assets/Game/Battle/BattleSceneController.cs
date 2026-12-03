using System;
using System.Collections;
using Game.AI;
using Shared.AI;
using Shared.Combat;
using Shared.Data;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;

namespace Game.BattleScene
{
    /// <summary>
    /// Scene trận: chạy trọn trận bằng BattleAi cho cả hai phe, rồi phát lại chuỗi sự kiện tuần tự.
    /// Gắn vào một GameObject trống trong scene. Mọi thứ khác (camera, sân, UI) được dựng bằng code.
    /// Logic trận không đọc trạng thái camera hay hiển thị.
    /// </summary>
    public sealed class BattleSceneController : MonoBehaviour
    {
        const string MasterAddress = "MasterData/master";
        const ulong Seed = 20261104;

        // Đội thử nghiệm, thứ tự = thứ tự ô từ trên xuống.
        static readonly int[] PlayerTeam = { 1, 2, 11, 12, 13 };
        static readonly int[] EnemyTeam = { 14, 21, 22, 24, 26 };

        // Tốc độ phát cố định (giây cho mỗi sự kiện).
        const float TurnPause = 0.5f;
        const float ActionStartedPause = 0.2f;
        const float ActionUsedPause = 0.45f;
        const float LungeSeconds = 0.12f;
        const float HitPause = 0.3f;
        const float MissPause = 0.35f;
        const float DiedFade = 0.5f;
        const float SkipPause = 0.4f;
        const float SmallPause = 0.25f;

        static readonly Color DamageColor = new Color(1f, 0.25f, 0.25f);
        static readonly Color BleedColor = new Color(0.6f, 0.05f, 0.1f);
        static readonly Color SelfColor = new Color(1f, 0.6f, 0.15f);
        static readonly Color HealColor = new Color(0.35f, 0.9f, 0.4f);
        static readonly Color GrayColor = new Color(0.7f, 0.7f, 0.7f);

        BattleCameraRig _rig;
        BattleStage _stage;
        BattleHud _hud;
        Battle _battle;

        IEnumerator Start()
        {
            MasterData master = null;
            yield return LoadMaster(m => master = m);
            AiProfileSet profiles = null;
            yield return AiProfileLoader.Load(p => profiles = p);

            var balance = new CombatBalance();
            _battle = new Battle(BuildTeam(master, PlayerTeam), BuildTeam(master, EnemyTeam), Seed, balance);
            RunToEnd(_battle, balance, profiles.Normal);

            _rig = new BattleCameraRig();
            _stage = BattleStage.Create(_battle, _rig.Camera);
            _hud = BattleHud.Create(_rig.Camera, _stage, _battle, OnCameraButton, Replay);
            _hud.SetCameraLabel(CameraLabel());
            foreach (var unit in _battle.Units)
                _hud.SetHp(unit.Index, unit.MaxHp);

            yield return Playback();
        }

        static UnitDef[] BuildTeam(MasterData master, int[] ids)
        {
            return Array.ConvertAll(ids, id => SampleUnits.Build(master, id));
        }

        internal static IEnumerator LoadMaster(Action<MasterData> done)
        {
            var handle = Addressables.LoadAssetAsync<TextAsset>(MasterAddress);
            yield return handle;
            if (handle.Status != AsyncOperationStatus.Succeeded)
                throw new InvalidOperationException($"Không nạp được dữ liệu Master {MasterAddress}.", handle.OperationException);

            var master = MasterDataCodec.Decode(handle.Result.bytes);
            Addressables.Release(handle);
            done(master);
        }

        // BattleAi điều khiển cả hai phe, mỗi phe một bộ chọn như Arena.Play.
        static void RunToEnd(Battle battle, CombatBalance balance, AiProfile profile)
        {
            var playerAi = new BattleAi(balance, Seed, profile);
            var enemyAi = new BattleAi(balance, Seed, profile);
            while (battle.Result == BattleResult.None)
            {
                var ai = battle.Units[battle.ActiveUnit].Side == Side.Player ? playerAi : enemyAi;
                var error = battle.Submit(ai.Choose(battle));
                if (error != CommandError.None)
                    throw new InvalidOperationException($"AI ra lệnh sai: {error}");
            }
        }

        void OnCameraButton()
        {
            // Đang chuyển thì bỏ qua. Không dừng việc phát sự kiện.
            if (_rig.Toggle())
                _hud.SetCameraLabel(CameraLabel());
        }

        string CameraLabel() => _rig.Current == BattleCameraRig.Mode.TwoPointFiveD ? "2.5D" : "3D";

        static void Replay() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        IEnumerator Playback()
        {
            foreach (var e in _battle.Events)
                yield return Handle(e);
        }

        IEnumerator Handle(BattleEvent e)
        {
            switch (e.Type)
            {
                case BattleEventType.TurnStarted:
                    HideRings();
                    _hud.SetTurn((int)e.Value);
                    yield return new WaitForSeconds(TurnPause);
                    break;

                case BattleEventType.ActionStarted:
                    HideRings();
                    _stage[e.Unit].Ring.enabled = true;
                    yield return new WaitForSeconds(ActionStartedPause);
                    break;

                case BattleEventType.ActionUsed:
                    Text(e.Unit, ActionName((ActionType)e.Value), Color.white, 44);
                    yield return new WaitForSeconds(ActionUsedPause);
                    break;

                case BattleEventType.Damaged:
                    _hud.SetHp(e.Target, e.TargetHp);
                    Text(e.Target, e.Crit ? e.Value + "!" : e.Value.ToString(), DamageColor, e.Crit ? 80 : 52);
                    yield return Lunge(e.Unit, e.Target);
                    yield return new WaitForSeconds(HitPause);
                    break;

                case BattleEventType.Missed:
                    Text(e.Target, "Trượt", GrayColor, 48);
                    yield return new WaitForSeconds(MissPause);
                    break;

                case BattleEventType.Died:
                    yield return Die(e.Target);
                    break;

                case BattleEventType.ActionSkipped:
                    Text(e.Unit, "Mất lượt", GrayColor, 48);
                    yield return new WaitForSeconds(SkipPause);
                    break;

                case BattleEventType.Healed:
                    _hud.SetHp(e.Target, e.TargetHp);
                    Text(e.Target, "+" + e.Value, HealColor, 52);
                    yield return new WaitForSeconds(HitPause);
                    break;

                case BattleEventType.BleedDamaged:
                    _hud.SetHp(e.Target, e.TargetHp);
                    Text(e.Target, e.Value.ToString(), BleedColor, 48);
                    yield return new WaitForSeconds(HitPause);
                    break;

                case BattleEventType.SelfDamaged:
                    _hud.SetHp(e.Target, e.TargetHp);
                    Text(e.Target, e.Value.ToString(), SelfColor, 48);
                    yield return new WaitForSeconds(HitPause);
                    break;

                case BattleEventType.ShieldAbsorbed:
                    Text(e.Target, "Chắn " + e.Value, GrayColor, 36);
                    yield return new WaitForSeconds(SmallPause);
                    break;

                case BattleEventType.EffectResisted:
                    Text(e.Target, "Kháng", GrayColor, 36);
                    yield return new WaitForSeconds(SmallPause);
                    break;

                case BattleEventType.EnergyChanged:
                case BattleEventType.EffectApplied:
                case BattleEventType.EffectRemoved:
                    Debug.Log($"[Battle] {e.Type} unit={e.Unit} target={e.Target} value={e.Value} effect={e.Effect?.Kind}");
                    break;

                case BattleEventType.BattleEnded:
                    HideRings();
                    _hud.ShowResult((BattleResult)e.Value == BattleResult.PlayerWin, _battle.Turn);
                    break;
            }
        }

        static string ActionName(ActionType action)
        {
            switch (action)
            {
                case ActionType.NormalAttack: return "Đánh thường";
                case ActionType.Skill1: return "Kỹ năng 1";
                default: return "Kỹ năng 2";
            }
        }

        void Text(int unit, string text, Color color, int size) => _hud.Float(_stage[unit].Head, text, color, size);

        void HideRings()
        {
            for (int i = 0; i < _stage.Count; i++)
                _stage[i].Ring.enabled = false;
        }

        // Lao nhẹ về phía mục tiêu rồi lùi. Chỉ đổi vị trí hiển thị.
        IEnumerator Lunge(int unit, int target)
        {
            var root = _stage[unit].Root;
            var home = _stage[unit].Home;
            var peak = home + (_stage[target].Home - home) * 0.25f;
            for (float t = 0f; t < LungeSeconds; t += Time.deltaTime)
            {
                root.position = Vector3.Lerp(home, peak, t / LungeSeconds);
                yield return null;
            }
            for (float t = 0f; t < LungeSeconds; t += Time.deltaTime)
            {
                root.position = Vector3.Lerp(peak, home, t / LungeSeconds);
                yield return null;
            }
            root.position = home;
        }

        IEnumerator Die(int unit)
        {
            var view = _stage[unit];
            view.Ring.enabled = false;
            view.Shadow.enabled = false;
            _hud.HideBar(unit);
            var color = view.Body.color;
            for (float t = 0f; t < DiedFade; t += Time.deltaTime)
            {
                color.a = 1f - t / DiedFade;
                view.Body.color = color;
                yield return null;
            }
            view.Body.enabled = false;
        }
    }
}
