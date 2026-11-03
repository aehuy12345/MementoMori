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

    [Serializable]
    public class CharacterDto
    {
        public long Id;
        public long CharacterId;
        /// <summary>Level hiển thị. Nhân vật trong ô Level Link có level theo ô, còn lại bằng OwnLevel.</summary>
        public int Level;
        /// <summary>Level gốc, nhân vật trở về level này khi gỡ khỏi ô.</summary>
        public int OwnLevel;
        public int Rarity;
        public bool IsBase;
    }

    [Serializable]
    public class LevelLinkSlotDto
    {
        public int SlotIndex;
        /// <summary>0 nếu ô trống.</summary>
        public long PlayerCharacterId;
        /// <summary>0 nếu ô không trong thời gian chờ.</summary>
        public long CooldownUntilUnix;
    }

    [Serializable]
    public class CharacterListResponse
    {
        public CharacterDto[] Characters;
        public LevelLinkSlotDto[] Slots;
    }

    [Serializable]
    public class LevelLinkSetRequest
    {
        public string RequestId;
        public long PlayerCharacterId;
    }

    [Serializable]
    public class LevelLinkRemoveRequest
    {
        public string RequestId;
    }

    [Serializable]
    public class LevelLinkError
    {
        public const string NoSlot = "NO_SLOT";
        public const string SlotOccupied = "SLOT_OCCUPIED";
        public const string SlotCooldown = "SLOT_COOLDOWN";
        public const string SlotEmpty = "SLOT_EMPTY";
        public const string AlreadyInSlot = "ALREADY_IN_SLOT";
        public const string IsBase = "IS_BASE";

        public string Code;
    }
}
