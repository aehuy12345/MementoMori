using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Shared.Data
{
    /// <summary>
    /// Đọc và ghi file Master đã bake. Viết tay, không dùng reflection, để chạy được trên IL2CPP.
    /// Sửa cấu trúc bản ghi thì sửa cả Write và Read, rồi tăng FormatVersion.
    /// </summary>
    public static class MasterDataCodec
    {
        private const uint Magic = 0x424D4D4D; // "MMMB"
        private const int FormatVersion = 2;

        public static byte[] Encode(MasterData data)
        {
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream, Encoding.UTF8);
            w.Write(Magic);
            w.Write(FormatVersion);
            WriteArray(w, data.Characters.Items, WriteCharacter);
            WriteArray(w, data.ActiveSkills.Items, WriteActiveSkill);
            WriteArray(w, data.PassiveSkills.Items, WritePassiveSkill);
            WriteArray(w, data.EffectGroups.Items, WriteEffectGroup);
            WriteArray(w, data.ElementBonuses.Items, WriteElementBonus);
            WriteArray(w, data.Quests.Items, WriteQuest);
            WriteArray(w, data.Chapters.Items, WriteChapter);
            WriteArray(w, data.BossBattleEnemies.Items, WriteBossBattleEnemy);
            WriteArray(w, data.CharacterLevels.Items, WriteCharacterLevel);
            WriteArray(w, data.CharacterRankUpMaterials.Items, WriteCharacterRankUpMaterial);
            WriteArray(w, data.CharacterPotentials.Items, WriteCharacterPotential);
            WriteArray(w, data.CharacterPotentialCoefficients.Items, WriteCharacterPotentialCoefficient);
            WriteArray(w, data.LevelLinks.Items, WriteLevelLink);
            WriteArray(w, data.PlayerRanks.Items, WritePlayerRank);
            WriteArray(w, data.OpenContents.Items, WriteOpenContent);
            WriteArray(w, data.Items.Items, WriteItem);
            WriteArray(w, data.RequiredCurrencies.Items, WriteRequiredCurrency);
            w.Flush();
            return stream.ToArray();
        }

        /// <exception cref="InvalidDataException">File không đúng định dạng hoặc khác phiên bản.</exception>
        /// <exception cref="EndOfStreamException">File bị cắt cụt.</exception>
        public static MasterData Decode(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes);
            using var r = new BinaryReader(stream, Encoding.UTF8);
            if (r.ReadUInt32() != Magic)
                throw new InvalidDataException("Không phải file Master đã bake.");
            int version = r.ReadInt32();
            if (version != FormatVersion)
                throw new InvalidDataException($"File Master phiên bản {version}, code cần {FormatVersion}.");

            var data = new MasterData(
                ReadArray(r, ReadCharacter),
                ReadArray(r, ReadActiveSkill),
                ReadArray(r, ReadPassiveSkill),
                ReadArray(r, ReadEffectGroup),
                ReadArray(r, ReadElementBonus),
                ReadArray(r, ReadQuest),
                ReadArray(r, ReadChapter),
                ReadArray(r, ReadBossBattleEnemy),
                ReadArray(r, ReadCharacterLevel),
                ReadArray(r, ReadCharacterRankUpMaterial),
                ReadArray(r, ReadCharacterPotential),
                ReadArray(r, ReadCharacterPotentialCoefficient),
                ReadArray(r, ReadLevelLink),
                ReadArray(r, ReadPlayerRank),
                ReadArray(r, ReadOpenContent),
                ReadArray(r, ReadItem),
                ReadArray(r, ReadRequiredCurrency),
                ComputeHash(bytes));

            if (stream.Position != stream.Length)
                throw new InvalidDataException("File Master còn dữ liệu thừa ở cuối.");
            return data;
        }

        private static string ComputeHash(byte[] bytes)
        {
            using var sha = SHA256.Create();
            var sb = new StringBuilder(64);
            foreach (byte b in sha.ComputeHash(bytes))
                sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        // Danh sách null trong JSON (ví dụ EffectGroupInfoList) được ghi thành rỗng; key null vẫn giữ là null.
        private static void WriteArray<T>(BinaryWriter w, T[] items, Action<BinaryWriter, T> writeItem)
        {
            w.Write(items?.Length ?? 0);
            if (items == null)
                return;
            foreach (var item in items)
                writeItem(w, item);
        }

        private static T[] ReadArray<T>(BinaryReader r, Func<BinaryReader, T> readItem)
        {
            int count = r.ReadInt32();
            if (count < 0 || count > r.BaseStream.Length - r.BaseStream.Position)
                throw new InvalidDataException("Độ dài danh sách không hợp lệ.");
            var items = new T[count];
            for (int i = 0; i < count; i++)
                items[i] = readItem(r);
            return items;
        }

        private static void WriteKey(BinaryWriter w, string value)
        {
            w.Write(value != null);
            if (value != null)
                w.Write(value);
        }

        private static string ReadKey(BinaryReader r) => r.ReadBoolean() ? r.ReadString() : null;

        private static void WriteId(BinaryWriter w, long id) => w.Write(id);

        private static long ReadId(BinaryReader r) => r.ReadInt64();

        private static void WriteCharacter(BinaryWriter w, CharacterRecord c)
        {
            w.Write(c.Id);
            WriteArray(w, c.ActiveSkillIds, WriteId);
            WriteBaseParameter(w, c.BaseParameterCoefficient);
            w.Write(c.BaseParameterGrossCoefficient);
            w.Write(c.CharacterType);
            w.Write(c.ElementType);
            WriteBattleParameter(w, c.InitialBattleParameter);
            w.Write(c.ItemRarityFlags);
            w.Write(c.JobFlags);
            WriteKey(w, c.Name2Key);
            WriteKey(w, c.NameKey);
            w.Write(c.NormalSkillId);
            WriteArray(w, c.PassiveSkillIds, WriteId);
            w.Write(c.RarityFlags);
            w.Write(c.RequireFragmentCount);
            WriteKey(w, c.EndTimeFixJST);
            WriteKey(w, c.StartTimeFixJST);
        }

        private static CharacterRecord ReadCharacter(BinaryReader r) => new CharacterRecord
        {
            Id = r.ReadInt64(),
            ActiveSkillIds = ReadArray(r, ReadId),
            BaseParameterCoefficient = ReadBaseParameter(r),
            BaseParameterGrossCoefficient = r.ReadInt32(),
            CharacterType = r.ReadInt32(),
            ElementType = r.ReadInt32(),
            InitialBattleParameter = ReadBattleParameter(r),
            ItemRarityFlags = r.ReadInt32(),
            JobFlags = r.ReadInt32(),
            Name2Key = ReadKey(r),
            NameKey = ReadKey(r),
            NormalSkillId = r.ReadInt64(),
            PassiveSkillIds = ReadArray(r, ReadId),
            RarityFlags = r.ReadInt32(),
            RequireFragmentCount = r.ReadInt32(),
            EndTimeFixJST = ReadKey(r),
            StartTimeFixJST = ReadKey(r),
        };

        private static void WriteActiveSkill(BinaryWriter w, ActiveSkillRecord s)
        {
            w.Write(s.Id);
            WriteKey(w, s.ActiveSkillConditions);
            WriteArray(w, s.ActiveSkillInfos, WriteActiveSkillInfo);
            WriteKey(w, s.NameKey);
            w.Write(s.SkillInitCoolTime);
            w.Write(s.SkillMaxCoolTime);
            w.Write(s.RootActiveSkillId);
        }

        private static ActiveSkillRecord ReadActiveSkill(BinaryReader r) => new ActiveSkillRecord
        {
            Id = r.ReadInt64(),
            ActiveSkillConditions = ReadKey(r),
            ActiveSkillInfos = ReadArray(r, ReadActiveSkillInfo),
            NameKey = ReadKey(r),
            SkillInitCoolTime = r.ReadInt32(),
            SkillMaxCoolTime = r.ReadInt32(),
            RootActiveSkillId = r.ReadInt64(),
        };

        private static void WriteActiveSkillInfo(BinaryWriter w, ActiveSkillInfo i)
        {
            w.Write(i.OrderNumber);
            WriteKey(w, i.DescriptionKey);
            w.Write(i.CharacterLevel);
            w.Write(i.EquipmentRarityFlags);
            w.Write(i.BlessingItemId);
            WriteArray(w, i.SubSetSkillIds, WriteId);
        }

        private static ActiveSkillInfo ReadActiveSkillInfo(BinaryReader r) => new ActiveSkillInfo
        {
            OrderNumber = r.ReadInt32(),
            DescriptionKey = ReadKey(r),
            CharacterLevel = r.ReadInt32(),
            EquipmentRarityFlags = r.ReadInt32(),
            BlessingItemId = r.ReadInt64(),
            SubSetSkillIds = ReadArray(r, ReadId),
        };

        private static void WritePassiveSkill(BinaryWriter w, PassiveSkillRecord s)
        {
            w.Write(s.Id);
            WriteKey(w, s.NameKey);
            WriteArray(w, s.PassiveSkillInfos, WritePassiveSkillInfo);
        }

        private static PassiveSkillRecord ReadPassiveSkill(BinaryReader r) => new PassiveSkillRecord
        {
            Id = r.ReadInt64(),
            NameKey = ReadKey(r),
            PassiveSkillInfos = ReadArray(r, ReadPassiveSkillInfo),
        };

        private static void WritePassiveSkillInfo(BinaryWriter w, PassiveSkillInfo i)
        {
            w.Write(i.OrderNumber);
            WriteKey(w, i.DescriptionKey);
            w.Write(i.CharacterLevel);
            w.Write(i.EquipmentRarityFlags);
            w.Write(i.BlessingItemId);
            WriteArray(w, i.PassiveSubSetSkillInfos, WritePassiveSubSet);
        }

        private static PassiveSkillInfo ReadPassiveSkillInfo(BinaryReader r) => new PassiveSkillInfo
        {
            OrderNumber = r.ReadInt32(),
            DescriptionKey = ReadKey(r),
            CharacterLevel = r.ReadInt32(),
            EquipmentRarityFlags = r.ReadInt32(),
            BlessingItemId = r.ReadInt64(),
            PassiveSubSetSkillInfos = ReadArray(r, ReadPassiveSubSet),
        };

        private static void WritePassiveSubSet(BinaryWriter w, PassiveSubSetSkillInfo s)
        {
            w.Write(s.PassiveTrigger);
            w.Write(s.SkillCoolTime);
            w.Write(s.SkillMaxCoolTime);
            w.Write(s.PassiveGroupId);
            w.Write(s.SubSetSkillId);
        }

        private static PassiveSubSetSkillInfo ReadPassiveSubSet(BinaryReader r) => new PassiveSubSetSkillInfo
        {
            PassiveTrigger = r.ReadInt32(),
            SkillCoolTime = r.ReadInt32(),
            SkillMaxCoolTime = r.ReadInt32(),
            PassiveGroupId = r.ReadInt64(),
            SubSetSkillId = r.ReadInt64(),
        };

        private static void WriteEffectGroup(BinaryWriter w, EffectGroupRecord e)
        {
            w.Write(e.Id);
            w.Write(e.CasterIconId);
            w.Write(e.CasterIconType);
            WriteKey(w, e.DescriptionKey);
            w.Write(e.IconId);
            w.Write(e.IconType);
            WriteKey(w, e.NameKey);
            w.Write(e.IsHide);
            w.Write(e.IsTurnHide);
            WriteArray(w, e.EffectGroupInfoList, WriteEffectGroupInfo);
        }

        private static EffectGroupRecord ReadEffectGroup(BinaryReader r) => new EffectGroupRecord
        {
            Id = r.ReadInt64(),
            CasterIconId = r.ReadInt64(),
            CasterIconType = r.ReadInt32(),
            DescriptionKey = ReadKey(r),
            IconId = r.ReadInt64(),
            IconType = r.ReadInt32(),
            NameKey = ReadKey(r),
            IsHide = r.ReadBoolean(),
            IsTurnHide = r.ReadBoolean(),
            EffectGroupInfoList = ReadArray(r, ReadEffectGroupInfo),
        };

        private static void WriteEffectGroupInfo(BinaryWriter w, EffectGroupInfo i)
        {
            w.Write(i.EffectGroupId);
            w.Write(i.OrderNumber);
        }

        private static EffectGroupInfo ReadEffectGroupInfo(BinaryReader r) => new EffectGroupInfo
        {
            EffectGroupId = r.ReadInt64(),
            OrderNumber = r.ReadInt32(),
        };

        private static void WriteElementBonus(BinaryWriter w, ElementBonusRecord b)
        {
            w.Write(b.Id);
            WriteArray(w, b.BattleParameterChangeInfos, WriteChangeInfo);
            w.Write(b.ConditionType);
            w.Write(b.Phase);
        }

        private static ElementBonusRecord ReadElementBonus(BinaryReader r) => new ElementBonusRecord
        {
            Id = r.ReadInt64(),
            BattleParameterChangeInfos = ReadArray(r, ReadChangeInfo),
            ConditionType = r.ReadInt32(),
            Phase = r.ReadInt32(),
        };

        private static void WriteChangeInfo(BinaryWriter w, BattleParameterChangeInfo c)
        {
            w.Write(c.BattleParameterType);
            w.Write(c.ChangeParameterType);
            w.Write(c.Value);
        }

        private static BattleParameterChangeInfo ReadChangeInfo(BinaryReader r) => new BattleParameterChangeInfo
        {
            BattleParameterType = r.ReadInt32(),
            ChangeParameterType = r.ReadInt32(),
            Value = r.ReadInt64(),
        };

        private static void WriteBaseParameter(BinaryWriter w, BaseParameterRecord b)
        {
            w.Write(b.Energy);
            w.Write(b.Health);
            w.Write(b.Intelligence);
            w.Write(b.Muscle);
        }

        private static BaseParameterRecord ReadBaseParameter(BinaryReader r) => new BaseParameterRecord
        {
            Energy = r.ReadInt32(),
            Health = r.ReadInt32(),
            Intelligence = r.ReadInt32(),
            Muscle = r.ReadInt32(),
        };

        private static void WriteBattleParameter(BinaryWriter w, BattleParameterRecord p)
        {
            w.Write(p.AttackPower);
            w.Write(p.Avoidance);
            w.Write(p.Critical);
            w.Write(p.CriticalDamageEnhance);
            w.Write(p.CriticalResist);
            w.Write(p.DamageEnhance);
            w.Write(p.DamageReflect);
            w.Write(p.DebuffHit);
            w.Write(p.DebuffResist);
            w.Write(p.Defense);
            w.Write(p.DefensePenetration);
            w.Write(p.Hit);
            w.Write(p.HP);
            w.Write(p.HpDrain);
            w.Write(p.MagicCriticalDamageRelax);
            w.Write(p.MagicDamageRelax);
            w.Write(p.PhysicalCriticalDamageRelax);
            w.Write(p.PhysicalDamageRelax);
            w.Write(p.Speed);
        }

        private static BattleParameterRecord ReadBattleParameter(BinaryReader r) => new BattleParameterRecord
        {
            AttackPower = r.ReadInt64(),
            Avoidance = r.ReadInt64(),
            Critical = r.ReadInt64(),
            CriticalDamageEnhance = r.ReadInt64(),
            CriticalResist = r.ReadInt64(),
            DamageEnhance = r.ReadInt64(),
            DamageReflect = r.ReadInt64(),
            DebuffHit = r.ReadInt64(),
            DebuffResist = r.ReadInt64(),
            Defense = r.ReadInt64(),
            DefensePenetration = r.ReadInt64(),
            Hit = r.ReadInt64(),
            HP = r.ReadInt64(),
            HpDrain = r.ReadInt64(),
            MagicCriticalDamageRelax = r.ReadInt64(),
            MagicDamageRelax = r.ReadInt64(),
            PhysicalCriticalDamageRelax = r.ReadInt64(),
            PhysicalDamageRelax = r.ReadInt64(),
            Speed = r.ReadInt64(),
        };

        private static void WriteQuest(BinaryWriter w, QuestRecord q)
        {
            w.Write(q.Id);
            w.Write(q.BaseBattlePower);
            w.Write(q.ChapterId);
            w.Write(q.GoldPerMinute);
            w.Write(q.MinCharacterExp);
            w.Write(q.MinPlayerExp);
            w.Write(q.PotentialJewelPerDay);
            w.Write(q.Population);
            w.Write(q.QuestDifficultyType);
            w.Write(q.QuestMapBuildingId);
        }

        private static QuestRecord ReadQuest(BinaryReader r) => new QuestRecord
        {
            Id = r.ReadInt64(),
            BaseBattlePower = r.ReadInt64(),
            ChapterId = r.ReadInt64(),
            GoldPerMinute = r.ReadInt32(),
            MinCharacterExp = r.ReadInt32(),
            MinPlayerExp = r.ReadInt32(),
            PotentialJewelPerDay = r.ReadInt32(),
            Population = r.ReadInt32(),
            QuestDifficultyType = r.ReadInt32(),
            QuestMapBuildingId = r.ReadInt64(),
        };

        private static void WriteChapter(BinaryWriter w, ChapterRecord c)
        {
            w.Write(c.Id);
            WriteKey(w, c.NameKey);
            w.Write(c.StateId);
            WriteKey(w, c.TextKey);
            WriteKey(w, c.TerritoryNameKey);
        }

        private static ChapterRecord ReadChapter(BinaryReader r) => new ChapterRecord
        {
            Id = r.ReadInt64(),
            NameKey = ReadKey(r),
            StateId = r.ReadInt64(),
            TextKey = ReadKey(r),
            TerritoryNameKey = ReadKey(r),
        };

        private static void WriteBossBattleEnemy(BinaryWriter w, BossBattleEnemyRecord b)
        {
            w.Write(b.Id);
            WriteArray(w, b.ActiveSkillIds, WriteId);
            WriteBaseParameter(w, b.BaseParameter);
            w.Write(b.BattleEnemyCharacterId);
            WriteBattleParameter(w, b.BattleParameter);
            w.Write(b.BattlePower);
            w.Write(b.CharacterRarityFlags);
            w.Write(b.ElementType);
            w.Write(b.EnemyAdjustId);
            w.Write(b.EnemyEquipmentId);
            w.Write(b.ExclusiveEquipmentRarityFlags);
            w.Write(b.EnemyRank);
            w.Write(b.JobFlags);
            WriteKey(w, b.NameKey);
            w.Write(b.NormalSkillId);
            WriteArray(w, b.PassiveSkillIds, WriteId);
            w.Write(b.UnitIconId);
            w.Write(b.UnitIconType);
        }

        private static BossBattleEnemyRecord ReadBossBattleEnemy(BinaryReader r) => new BossBattleEnemyRecord
        {
            Id = r.ReadInt64(),
            ActiveSkillIds = ReadArray(r, ReadId),
            BaseParameter = ReadBaseParameter(r),
            BattleEnemyCharacterId = r.ReadInt64(),
            BattleParameter = ReadBattleParameter(r),
            BattlePower = r.ReadInt64(),
            CharacterRarityFlags = r.ReadInt32(),
            ElementType = r.ReadInt32(),
            EnemyAdjustId = r.ReadInt64(),
            EnemyEquipmentId = r.ReadInt64(),
            ExclusiveEquipmentRarityFlags = r.ReadInt32(),
            EnemyRank = r.ReadInt32(),
            JobFlags = r.ReadInt32(),
            NameKey = ReadKey(r),
            NormalSkillId = r.ReadInt64(),
            PassiveSkillIds = ReadArray(r, ReadId),
            UnitIconId = r.ReadInt64(),
            UnitIconType = r.ReadInt32(),
        };

        private static void WriteItemCount(BinaryWriter w, ItemCountInfo i)
        {
            w.Write(i.ItemCount);
            w.Write(i.ItemId);
            w.Write(i.ItemType);
        }

        private static ItemCountInfo ReadItemCount(BinaryReader r) => new ItemCountInfo
        {
            ItemCount = r.ReadInt64(),
            ItemId = r.ReadInt64(),
            ItemType = r.ReadInt32(),
        };

        private static void WriteCharacterLevel(BinaryWriter w, CharacterLevelRecord c)
        {
            w.Write(c.Id);
            w.Write(c.Level);
            WriteArray(w, c.RequiredItemList, WriteItemCount);
        }

        private static CharacterLevelRecord ReadCharacterLevel(BinaryReader r) => new CharacterLevelRecord
        {
            Id = r.ReadInt64(),
            Level = r.ReadInt32(),
            RequiredItemList = ReadArray(r, ReadItemCount),
        };

        private static void WriteCharacterRankUpMaterial(BinaryWriter w, CharacterRankUpMaterialRecord m)
        {
            w.Write(m.Id);
            w.Write(m.ElementClassification);
            w.Write(m.MaterialRankFlags);
            w.Write(m.MaterialRankSecondFlags);
            w.Write(m.RankFlags);
            w.Write(m.RankUpResultRarityFlags);
            w.Write(m.UpType);
        }

        private static CharacterRankUpMaterialRecord ReadCharacterRankUpMaterial(BinaryReader r) => new CharacterRankUpMaterialRecord
        {
            Id = r.ReadInt64(),
            ElementClassification = r.ReadInt32(),
            MaterialRankFlags = r.ReadInt32(),
            MaterialRankSecondFlags = r.ReadInt32(),
            RankFlags = r.ReadInt32(),
            RankUpResultRarityFlags = r.ReadInt32(),
            UpType = r.ReadInt32(),
        };

        private static void WriteCharacterPotential(BinaryWriter w, CharacterPotentialRecord p)
        {
            w.Write(p.Id);
            w.Write(p.CharacterLevel);
            w.Write(p.CharacterSubLevel);
            w.Write(p.TotalBaseParameter);
        }

        private static CharacterPotentialRecord ReadCharacterPotential(BinaryReader r) => new CharacterPotentialRecord
        {
            Id = r.ReadInt64(),
            CharacterLevel = r.ReadInt32(),
            CharacterSubLevel = r.ReadInt32(),
            TotalBaseParameter = r.ReadInt64(),
        };

        private static void WriteCharacterPotentialCoefficient(BinaryWriter w, CharacterPotentialCoefficientRecord c)
        {
            w.Write(c.Id);
            w.Write(c.InitialRarityFlags);
            w.Write(c.RarityFlags);
            w.Write(c.RarityCoefficientInfo.MPerBillion);
            w.Write(c.RarityCoefficientInfo.B);
        }

        private static CharacterPotentialCoefficientRecord ReadCharacterPotentialCoefficient(BinaryReader r) => new CharacterPotentialCoefficientRecord
        {
            Id = r.ReadInt64(),
            InitialRarityFlags = r.ReadInt32(),
            RarityFlags = r.ReadInt32(),
            RarityCoefficientInfo = new RarityCoefficientInfo
            {
                MPerBillion = r.ReadInt64(),
                B = r.ReadInt64(),
            },
        };

        private static void WriteLevelLink(BinaryWriter w, LevelLinkRecord l)
        {
            w.Write(l.Id);
            w.Write(l.PartyLevel);
            w.Write(l.PartySubLevel);
            WriteArray(w, l.RequiredLevelUpItems, WriteItemCount);
        }

        private static LevelLinkRecord ReadLevelLink(BinaryReader r) => new LevelLinkRecord
        {
            Id = r.ReadInt64(),
            PartyLevel = r.ReadInt32(),
            PartySubLevel = r.ReadInt32(),
            RequiredLevelUpItems = ReadArray(r, ReadItemCount),
        };

        private static void WritePlayerRank(BinaryWriter w, PlayerRankRecord p)
        {
            w.Write(p.Id);
            w.Write(p.Rank);
            w.Write(p.RequiredTotalExp);
            WriteKey(w, p.StartTimeFixJST);
            w.Write(p.AttackPowerBonus);
            w.Write(p.AttackPowerPercentBonus);
            w.Write(p.HpBonus);
            w.Write(p.HpPercentBonus);
            w.Write(p.DefensePenetrationBonus);
            w.Write(p.DamageEnhanceBonus);
            w.Write(p.CriticalBonus);
            w.Write(p.HitBonus);
            w.Write(p.AvoidanceBonus);
            w.Write(p.DebuffHitBonus);
            w.Write(p.SpeedBonus);
            w.Write(p.CriticalDamageEnhanceBonus);
            w.Write(p.DamageReflectBonus);
            w.Write(p.HpDrainBonus);
            w.Write(p.HitDirectPercentBonus);
            w.Write(p.LevelLinkMemberMaxCount);
        }

        private static PlayerRankRecord ReadPlayerRank(BinaryReader r) => new PlayerRankRecord
        {
            Id = r.ReadInt64(),
            Rank = r.ReadInt32(),
            RequiredTotalExp = r.ReadInt64(),
            StartTimeFixJST = ReadKey(r),
            AttackPowerBonus = r.ReadInt32(),
            AttackPowerPercentBonus = r.ReadInt32(),
            HpBonus = r.ReadInt32(),
            HpPercentBonus = r.ReadInt32(),
            DefensePenetrationBonus = r.ReadInt32(),
            DamageEnhanceBonus = r.ReadInt32(),
            CriticalBonus = r.ReadInt32(),
            HitBonus = r.ReadInt32(),
            AvoidanceBonus = r.ReadInt32(),
            DebuffHitBonus = r.ReadInt32(),
            SpeedBonus = r.ReadInt32(),
            CriticalDamageEnhanceBonus = r.ReadInt32(),
            DamageReflectBonus = r.ReadInt32(),
            HpDrainBonus = r.ReadInt32(),
            HitDirectPercentBonus = r.ReadInt32(),
            LevelLinkMemberMaxCount = r.ReadInt32(),
        };

        private static void WriteOpenContent(BinaryWriter w, OpenContentRecord o)
        {
            w.Write(o.Id);
            WriteKey(w, o.AssetPath);
            WriteKey(w, o.DescriptionKey);
            WriteKey(w, o.GuideDescriptionKey);
            w.Write(o.GuideOrderNumber);
            w.Write(o.GuideStartValue);
            w.Write(o.IsActiveGuide);
            w.Write(o.OpenCommandType);
            w.Write(o.OpenContentType);
            w.Write(o.OpenContentValue);
            WriteKey(w, o.ToastKey);
            w.Write(o.TutorialId);
        }

        private static OpenContentRecord ReadOpenContent(BinaryReader r) => new OpenContentRecord
        {
            Id = r.ReadInt64(),
            AssetPath = ReadKey(r),
            DescriptionKey = ReadKey(r),
            GuideDescriptionKey = ReadKey(r),
            GuideOrderNumber = r.ReadInt32(),
            GuideStartValue = r.ReadInt32(),
            IsActiveGuide = r.ReadBoolean(),
            OpenCommandType = r.ReadInt32(),
            OpenContentType = r.ReadInt32(),
            OpenContentValue = r.ReadInt64(),
            ToastKey = ReadKey(r),
            TutorialId = r.ReadInt64(),
        };

        private static void WriteItem(BinaryWriter w, ItemRecord i)
        {
            w.Write(i.Id);
            WriteKey(w, i.DescriptionKey);
            WriteKey(w, i.DisplayName);
            WriteKey(w, i.EndTime);
            w.Write(i.ItemId);
            w.Write(i.ItemRarityFlags);
            w.Write(i.ItemType);
            w.Write(i.MaxItemCount);
            WriteKey(w, i.NameKey);
            w.Write(i.IconId);
            w.Write(i.SecondaryFrameNum);
            w.Write(i.SecondaryFrameType);
            w.Write(i.SortOrder);
            WriteKey(w, i.StartTime);
            w.Write(i.TransferSpotId);
        }

        private static ItemRecord ReadItem(BinaryReader r) => new ItemRecord
        {
            Id = r.ReadInt64(),
            DescriptionKey = ReadKey(r),
            DisplayName = ReadKey(r),
            EndTime = ReadKey(r),
            ItemId = r.ReadInt64(),
            ItemRarityFlags = r.ReadInt32(),
            ItemType = r.ReadInt32(),
            MaxItemCount = r.ReadInt64(),
            NameKey = ReadKey(r),
            IconId = r.ReadInt64(),
            SecondaryFrameNum = r.ReadInt32(),
            SecondaryFrameType = r.ReadInt32(),
            SortOrder = r.ReadInt32(),
            StartTime = ReadKey(r),
            TransferSpotId = r.ReadInt64(),
        };

        private static void WriteRequiredCurrency(BinaryWriter w, RequiredCurrencyRecord c)
        {
            w.Write(c.Id);
            w.Write(c.BossBattle);
            w.Write(c.Count);
            w.Write(c.LegendLeague);
            w.Write(c.Pvp);
            w.Write(c.Quick);
            w.Write(c.TowerBattle);
            w.Write(c.LevelLinkMember);
        }

        private static RequiredCurrencyRecord ReadRequiredCurrency(BinaryReader r) => new RequiredCurrencyRecord
        {
            Id = r.ReadInt64(),
            BossBattle = r.ReadInt32(),
            Count = r.ReadInt32(),
            LegendLeague = r.ReadInt32(),
            Pvp = r.ReadInt32(),
            Quick = r.ReadInt32(),
            TowerBattle = r.ReadInt32(),
            LevelLinkMember = r.ReadInt32(),
        };
    }
}
