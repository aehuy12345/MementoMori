using System;
using System.Collections;
using System.Text;
using Shared.Net;
using UnityEngine;
using UnityEngine.Networking;

namespace Game.Net
{
    /// <summary>
    /// Màn đăng nhập khách tạm thời (IMGUI). Gắn vào một GameObject trong scene đầu tiên.
    /// </summary>
    public class LoginScreen : MonoBehaviour
    {
        const string AccountIdKey = "guest.accountId";
        const string SecretKey = "guest.secret";

        [SerializeField] string serverUrl = "http://localhost:5000";

        string _status = "";
        bool _busy;

        public static string Token { get; private set; }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(20, 20, 500, 300));
            GUILayout.Label("Server: " + serverUrl);
            if (Token == null)
            {
                GUI.enabled = !_busy;
                if (GUILayout.Button("Chơi khách", GUILayout.Height(40)))
                    StartCoroutine(GuestLogin());
                GUI.enabled = true;
            }
            GUILayout.Label(_status);
            GUILayout.EndArea();
        }

        IEnumerator GuestLogin()
        {
            _busy = true;
            _status = "Đang kết nối...";

            // Thử tối đa 2 lần: nếu tài khoản đã lưu không còn trên server (401) thì tạo tài khoản khách mới.
            for (int attempt = 0; attempt < 2 && Token == null; attempt++)
            {
                if (!PlayerPrefs.HasKey(AccountIdKey))
                {
                    GuestRegisterResponse reg = null;
                    yield return Post("/auth/guest", "{}", null, r => reg = JsonUtility.FromJson<GuestRegisterResponse>(r), _ => { });
                    if (reg == null)
                        break;
                    PlayerPrefs.SetString(AccountIdKey, reg.AccountId);
                    PlayerPrefs.SetString(SecretKey, reg.Secret);
                    PlayerPrefs.Save();
                }

                var body = JsonUtility.ToJson(new LoginRequest
                {
                    AccountId = PlayerPrefs.GetString(AccountIdKey),
                    Secret = PlayerPrefs.GetString(SecretKey),
                });
                long failCode = 0;
                yield return Post("/auth/login", body, null, r => Token = JsonUtility.FromJson<LoginResponse>(r).Token, c => failCode = c);
                if (Token == null && failCode != 401)
                    break;
                if (Token == null)
                {
                    PlayerPrefs.DeleteKey(AccountIdKey);
                    PlayerPrefs.DeleteKey(SecretKey);
                }
            }

            if (Token != null)
            {
                yield return Get("/me", Token, r =>
                {
                    var me = JsonUtility.FromJson<MeResponse>(r);
                    _status = "Đã đăng nhập: " + me.AccountId;
                }, _ => { });
            }
            _busy = false;
        }

        IEnumerator Post(string path, string json, string token, Action<string> onOk, Action<long> onFail)
        {
            var req = new UnityWebRequest(serverUrl + path, "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
            };
            req.SetRequestHeader("Content-Type", "application/json");
            return Send(req, token, onOk, onFail);
        }

        IEnumerator Get(string path, string token, Action<string> onOk, Action<long> onFail)
        {
            return Send(UnityWebRequest.Get(serverUrl + path), token, onOk, onFail);
        }

        IEnumerator Send(UnityWebRequest req, string token, Action<string> onOk, Action<long> onFail)
        {
            using (req)
            {
                if (token != null)
                    req.SetRequestHeader("Authorization", "Bearer " + token);
                req.timeout = 10;
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    onOk(req.downloadHandler.text);
                }
                else
                {
                    _status = req.result == UnityWebRequest.Result.ConnectionError
                        ? "Không kết nối được máy chủ"
                        : $"Lỗi {req.responseCode}: {req.error}";
                    onFail(req.responseCode);
                }
            }
        }
    }
}
