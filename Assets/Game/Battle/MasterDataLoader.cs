using System;
using System.Collections;
using Shared.Data;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Game.BattleScene
{
    /// <summary>Nạp dữ liệu Master qua Addressables. Nạp thất bại thì ném lỗi. Chạy bằng StartCoroutine.</summary>
    public static class MasterDataLoader
    {
        const string MasterAddress = "MasterData/master";

        public static IEnumerator Load(Action<MasterData> done)
        {
            var handle = Addressables.LoadAssetAsync<TextAsset>(MasterAddress);
            yield return handle;
            if (handle.Status != AsyncOperationStatus.Succeeded)
                throw new InvalidOperationException($"Không nạp được dữ liệu Master {MasterAddress}.", handle.OperationException);

            var master = MasterDataCodec.Decode(handle.Result.bytes);
            Addressables.Release(handle);
            done(master);
        }
    }
}
