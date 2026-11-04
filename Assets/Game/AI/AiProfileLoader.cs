using System;
using System.Collections;
using Shared.AI;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Game.AI
{
    /// <summary>
    /// Nạp 3 hồ sơ AI qua Addressables. Nạp thất bại thì ném lỗi, không dùng số tay thay thế.
    /// Chạy bằng StartCoroutine.
    /// </summary>
    public static class AiProfileLoader
    {
        public static IEnumerator Load(Action<AiProfileSet> done)
        {
            var set = new AiProfileSet();
            yield return LoadOne("AiProfiles/easy", p => set.Easy = p);
            yield return LoadOne("AiProfiles/normal", p => set.Normal = p);
            yield return LoadOne("AiProfiles/strong", p => set.Strong = p);
            done(set);
        }

        static IEnumerator LoadOne(string address, Action<AiProfile> done)
        {
            var handle = Addressables.LoadAssetAsync<TextAsset>(address);
            yield return handle;

            if (handle.Status != AsyncOperationStatus.Succeeded)
                throw new InvalidOperationException($"Không nạp được hồ sơ AI {address}.", handle.OperationException);

            done(JsonUtility.FromJson<AiProfile>(handle.Result.text));
            Addressables.Release(handle);
        }
    }
}
