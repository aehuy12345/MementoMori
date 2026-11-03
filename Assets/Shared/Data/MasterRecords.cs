namespace Shared.Data
{
    // Giữ tên và cấu trúc gần với *MB.json để nạp lại được dữ liệu gốc (PRD.md mục 1.2). Bỏ Memo và IsIgnore.
    // Id dùng long vì có giá trị vượt Int32, ví dụ PassiveSkillMB 5504157004.

    public sealed class CharacterRecord
    {
        public long Id;
        public long[] ActiveSkillIds;
        public BaseParameterRecord BaseParameterCoefficient;
        public int BaseParameterGrossCoefficient;
        public int CharacterType;
        public int ElementType;
        public BattleParameterRecord InitialBattleParameter;
        public int ItemRarityFlags;
        public int JobFlags;
        public string Name2Key;
        public string NameKey;
        public long NormalSkillId;
        public long[] PassiveSkillIds;
        public int RarityFlags;
        public int RequireFragmentCount;
        public string EndTimeFixJST;
        public string StartTimeFixJST;
    }

    public sealed class BaseParameterRecord
    {
        public int Energy;
        public int Health;
        public int Intelligence;
        public int Muscle;
    }

    public sealed class BattleParameterRecord
    {
        public long AttackPower;
        public long Avoidance;
        public long Critical;
        public long CriticalDamageEnhance;
        public long CriticalResist;
        public long DamageEnhance;
        public long DamageReflect;
        public long DebuffHit;
        public long DebuffResist;
        public long Defense;
        public long DefensePenetration;
        public long Hit;
        public long HP;
        public long HpDrain;
        public long MagicCriticalDamageRelax;
        public long MagicDamageRelax;
        public long PhysicalCriticalDamageRelax;
        public long PhysicalDamageRelax;
        public long Speed;
    }

    public sealed class ActiveSkillRecord
    {
        public long Id;
        public string ActiveSkillConditions;
        public ActiveSkillInfo[] ActiveSkillInfos;
        public string NameKey;
        public int SkillInitCoolTime;
        public int SkillMaxCoolTime;
        public long RootActiveSkillId;
    }

    public sealed class ActiveSkillInfo
    {
        public int OrderNumber;
        public string DescriptionKey;
        public int CharacterLevel;
        public int EquipmentRarityFlags;
        public long BlessingItemId;
        public long[] SubSetSkillIds;
    }

    public sealed class PassiveSkillRecord
    {
        public long Id;
        public string NameKey;
        public PassiveSkillInfo[] PassiveSkillInfos;
    }

    public sealed class PassiveSkillInfo
    {
        public int OrderNumber;
        public string DescriptionKey;
        public int CharacterLevel;
        public int EquipmentRarityFlags;
        public long BlessingItemId;
        public PassiveSubSetSkillInfo[] PassiveSubSetSkillInfos;
    }

    public sealed class PassiveSubSetSkillInfo
    {
        public int PassiveTrigger;
        public int SkillCoolTime;
        public int SkillMaxCoolTime;
        public long PassiveGroupId;
        public long SubSetSkillId;
    }

    public sealed class EffectGroupRecord
    {
        public long Id;
        public long CasterIconId;
        public int CasterIconType;
        public string DescriptionKey;
        public long IconId;
        public int IconType;
        public string NameKey;
        public bool IsHide;
        public bool IsTurnHide;
        public EffectGroupInfo[] EffectGroupInfoList;
    }

    public sealed class EffectGroupInfo
    {
        public long EffectGroupId;
        public int OrderNumber;
    }

    public sealed class ElementBonusRecord
    {
        public long Id;
        public BattleParameterChangeInfo[] BattleParameterChangeInfos;
        public int ConditionType;
        public int Phase;
    }

    public sealed class BattleParameterChangeInfo
    {
        public int BattleParameterType;
        public int ChangeParameterType;
        public long Value;
    }

    public sealed class QuestRecord
    {
        public long Id;
        public long BaseBattlePower;
        public long ChapterId;
        public int GoldPerMinute;
        public int MinCharacterExp;
        public int MinPlayerExp;
        public int PotentialJewelPerDay;
        public int Population;
        public int QuestDifficultyType;
        public long QuestMapBuildingId;
    }

    public sealed class ChapterRecord
    {
        public long Id;
        public string NameKey;
        public long StateId;
        public string TextKey;
        public string TerritoryNameKey;
    }

    /// <summary>Không có trường trỏ tới màn. Id = 20000000 + QuestId × 100 + slot.</summary>
    public sealed class BossBattleEnemyRecord
    {
        public long Id;
        public long[] ActiveSkillIds;
        public BaseParameterRecord BaseParameter;
        public long BattleEnemyCharacterId;
        public BattleParameterRecord BattleParameter;
        public long BattlePower;
        public int CharacterRarityFlags;
        public int ElementType;
        public long EnemyAdjustId;
        public long EnemyEquipmentId;
        public int ExclusiveEquipmentRarityFlags;
        public int EnemyRank;
        public int JobFlags;
        public string NameKey;
        public long NormalSkillId;
        public long[] PassiveSkillIds;
        public long UnitIconId;
        public int UnitIconType;
    }

    public sealed class ItemCountInfo
    {
        public long ItemCount;
        public long ItemId;
        public int ItemType;
    }

    public sealed class CharacterLevelRecord
    {
        public long Id;
        public int Level;
        public ItemCountInfo[] RequiredItemList;
    }

    public sealed class CharacterRankUpMaterialRecord
    {
        public long Id;
        public int ElementClassification;
        public int MaterialRankFlags;
        public int MaterialRankSecondFlags;
        public int RankFlags;
        public int RankUpResultRarityFlags;
        public int UpType;
    }

    public sealed class CharacterPotentialRecord
    {
        public long Id;
        public int CharacterLevel;
        public int CharacterSubLevel;
        public long TotalBaseParameter;
    }

    public sealed class CharacterPotentialCoefficientRecord
    {
        public long Id;
        public int InitialRarityFlags;
        public int RarityFlags;
        public RarityCoefficientInfo RarityCoefficientInfo;
    }

    /// <summary>Master ghi m là số thực. Bake thành số nguyên để không có số thực trong dữ liệu dùng chung.</summary>
    public sealed class RarityCoefficientInfo
    {
        /// <summary>m × 1.000.000.000, làm tròn.</summary>
        public long MPerBillion;
        public long B;
    }

    public sealed class LevelLinkRecord
    {
        public long Id;
        public int PartyLevel;
        public int PartySubLevel;
        public ItemCountInfo[] RequiredLevelUpItems;
    }

    public sealed class PlayerRankRecord
    {
        public long Id;
        public int Rank;
        public long RequiredTotalExp;
        public string StartTimeFixJST;
        public int AttackPowerBonus;
        public int AttackPowerPercentBonus;
        public int HpBonus;
        public int HpPercentBonus;
        public int DefensePenetrationBonus;
        public int DamageEnhanceBonus;
        public int CriticalBonus;
        public int HitBonus;
        public int AvoidanceBonus;
        public int DebuffHitBonus;
        public int SpeedBonus;
        public int CriticalDamageEnhanceBonus;
        public int DamageReflectBonus;
        public int HpDrainBonus;
        public int HitDirectPercentBonus;
        public int LevelLinkMemberMaxCount;
    }

    public sealed class OpenContentRecord
    {
        public long Id;
        public string AssetPath;
        public string DescriptionKey;
        public string GuideDescriptionKey;
        public int GuideOrderNumber;
        public int GuideStartValue;
        public bool IsActiveGuide;
        public int OpenCommandType;
        public int OpenContentType;
        public long OpenContentValue;
        public string ToastKey;
        public long TutorialId;
    }

    public sealed class ItemRecord
    {
        public long Id;
        public string DescriptionKey;
        public string DisplayName;
        public string EndTime;
        public long ItemId;
        public int ItemRarityFlags;
        public int ItemType;
        public long MaxItemCount;
        public string NameKey;
        public long IconId;
        public int SecondaryFrameNum;
        public int SecondaryFrameType;
        public int SortOrder;
        public string StartTime;
        public long TransferSpotId;
    }

    public sealed class RequiredCurrencyRecord
    {
        public long Id;
        public int BossBattle;
        public int Count;
        public int LegendLeague;
        public int Pvp;
        public int Quick;
        public int TowerBattle;
        public int LevelLinkMember;
    }
}
