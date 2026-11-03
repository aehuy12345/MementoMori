using System;

namespace Shared.Net
{
    // DTO dùng chung client/server. Public field + [Serializable] để Unity JsonUtility đọc được;
    // server bật IncludeFields và giữ nguyên tên field (PascalCase).

    [Serializable]
    public class VersionResponse
    {
        public string MasterHash;
    }

    [Serializable]
    public class GuestRegisterResponse
    {
        public string AccountId;
        public string Secret;
    }

    [Serializable]
    public class LoginRequest
    {
        public string AccountId;
        public string Secret;
    }

    [Serializable]
    public class LoginResponse
    {
        public string Token;
    }

    [Serializable]
    public class MeResponse
    {
        public string AccountId;
        public long CreatedAtUnix;
    }

    [Serializable]
    public class PlayerItemDto
    {
        public int ItemType;
        public long ItemId;
        public long Count;
    }

    [Serializable]
    public class PlayerResponse
    {
        public int Rank;
        public long Exp;
        public int PartyLevel;
        public long MaxQuestId;
        public PlayerItemDto[] Items;
    }

    [Serializable]
    public class LevelUpRequest
    {
        public string RequestId;
        public int Count;
    }

    [Serializable]
    public class LevelUpResponse
    {
        public int Level;
        public int LevelsGained;
        public int PartyLevel;
        public PlayerItemDto[] Items;
    }

    [Serializable]
    public class LevelUpError
    {
        public const string InLevelLink = "IN_LEVEL_LINK";
        public const string PartyLevelMode = "PARTY_LEVEL_MODE";
        public const string RarityCap = "RARITY_CAP";
        public const string NotEnoughItems = "NOT_ENOUGH_ITEMS";

        public string Code;
        public PlayerItemDto[] Missing;
    }
}
