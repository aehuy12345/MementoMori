using Shared.Data;

namespace Shared.Combat
{
    /// <summary>
    /// Dựng UnitDef cho 15 nhân vật mẫu (NhanVatMau.md) từ Master và SampleSkills, ở level thử nghiệm.
    /// Dùng chung cho công cụ train bot và client.
    /// </summary>
    public static class SampleUnits
    {
        public const int Level = 100;
        const int SorcererJob = 4;

        public static readonly int[] CharacterIds = { 1, 2, 11, 12, 13, 14, 21, 22, 24, 26, 31, 33, 34, 38, 41 };

        public static UnitDef Build(MasterData master, int id)
        {
            var character = master.Characters[id];
            return new UnitDef
            {
                CharacterId = id,
                Element = (Element)character.ElementType,
                NormalAttackType = character.JobFlags == SorcererJob ? DamageType.Magical : DamageType.Physical,
                Stats = CharacterStats.Build(master, id, character.RarityFlags, Level),
                Skill1 = SampleSkills.ById[id * 1000 + 1],
                Skill2 = SampleSkills.ById[id * 1000 + 2],
            };
        }
    }
}
