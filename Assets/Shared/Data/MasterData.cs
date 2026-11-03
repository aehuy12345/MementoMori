using System;
using System.Collections.Generic;

namespace Shared.Data
{
    /// <summary>Một bảng Master: duyệt theo thứ tự Id đã bake, tra nhanh theo Id.</summary>
    public sealed class MasterTable<T>
    {
        private readonly Dictionary<long, T> _byId;

        public T[] Items { get; }

        public MasterTable(T[] items, Func<T, long> getId)
        {
            Items = items;
            _byId = new Dictionary<long, T>(items.Length);
            foreach (var item in items)
                _byId.Add(getId(item), item);
        }

        public T this[long id] => _byId[id];

        public bool Contains(long id) => _byId.ContainsKey(id);
    }

    public sealed class MasterData
    {
        public MasterTable<CharacterRecord> Characters { get; }
        public MasterTable<ActiveSkillRecord> ActiveSkills { get; }
        public MasterTable<PassiveSkillRecord> PassiveSkills { get; }
        public MasterTable<EffectGroupRecord> EffectGroups { get; }
        public MasterTable<ElementBonusRecord> ElementBonuses { get; }
        public MasterTable<QuestRecord> Quests { get; }
        public MasterTable<ChapterRecord> Chapters { get; }
        public MasterTable<BossBattleEnemyRecord> BossBattleEnemies { get; }
        public MasterTable<CharacterLevelRecord> CharacterLevels { get; }
        public MasterTable<CharacterRankUpMaterialRecord> CharacterRankUpMaterials { get; }
        public MasterTable<CharacterPotentialRecord> CharacterPotentials { get; }
        public MasterTable<CharacterPotentialCoefficientRecord> CharacterPotentialCoefficients { get; }
        public MasterTable<LevelLinkRecord> LevelLinks { get; }
        public MasterTable<PlayerRankRecord> PlayerRanks { get; }
        public MasterTable<OpenContentRecord> OpenContents { get; }
        public MasterTable<ItemRecord> Items { get; }
        public MasterTable<RequiredCurrencyRecord> RequiredCurrencies { get; }

        /// <summary>masterHash: SHA-256 của file đã bake. Chỉ có khi nạp qua <see cref="MasterDataCodec.Decode"/>.</summary>
        public string Hash { get; }

        public MasterData(
            CharacterRecord[] characters,
            ActiveSkillRecord[] activeSkills,
            PassiveSkillRecord[] passiveSkills,
            EffectGroupRecord[] effectGroups,
            ElementBonusRecord[] elementBonuses,
            QuestRecord[] quests,
            ChapterRecord[] chapters,
            BossBattleEnemyRecord[] bossBattleEnemies,
            CharacterLevelRecord[] characterLevels,
            CharacterRankUpMaterialRecord[] characterRankUpMaterials,
            CharacterPotentialRecord[] characterPotentials,
            CharacterPotentialCoefficientRecord[] characterPotentialCoefficients,
            LevelLinkRecord[] levelLinks,
            PlayerRankRecord[] playerRanks,
            OpenContentRecord[] openContents,
            ItemRecord[] items,
            RequiredCurrencyRecord[] requiredCurrencies,
            string hash = null)
        {
            Characters = new MasterTable<CharacterRecord>(characters, r => r.Id);
            ActiveSkills = new MasterTable<ActiveSkillRecord>(activeSkills, r => r.Id);
            PassiveSkills = new MasterTable<PassiveSkillRecord>(passiveSkills, r => r.Id);
            EffectGroups = new MasterTable<EffectGroupRecord>(effectGroups, r => r.Id);
            ElementBonuses = new MasterTable<ElementBonusRecord>(elementBonuses, r => r.Id);
            Quests = new MasterTable<QuestRecord>(quests, r => r.Id);
            Chapters = new MasterTable<ChapterRecord>(chapters, r => r.Id);
            BossBattleEnemies = new MasterTable<BossBattleEnemyRecord>(bossBattleEnemies, r => r.Id);
            CharacterLevels = new MasterTable<CharacterLevelRecord>(characterLevels, r => r.Id);
            CharacterRankUpMaterials = new MasterTable<CharacterRankUpMaterialRecord>(characterRankUpMaterials, r => r.Id);
            CharacterPotentials = new MasterTable<CharacterPotentialRecord>(characterPotentials, r => r.Id);
            CharacterPotentialCoefficients = new MasterTable<CharacterPotentialCoefficientRecord>(characterPotentialCoefficients, r => r.Id);
            LevelLinks = new MasterTable<LevelLinkRecord>(levelLinks, r => r.Id);
            PlayerRanks = new MasterTable<PlayerRankRecord>(playerRanks, r => r.Id);
            OpenContents = new MasterTable<OpenContentRecord>(openContents, r => r.Id);
            Items = new MasterTable<ItemRecord>(items, r => r.Id);
            RequiredCurrencies = new MasterTable<RequiredCurrencyRecord>(requiredCurrencies, r => r.Id);
            Hash = hash;
        }
    }
}
