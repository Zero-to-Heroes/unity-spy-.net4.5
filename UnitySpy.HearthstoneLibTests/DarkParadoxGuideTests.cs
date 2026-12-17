namespace HackF5.UnitySpy.HearthstoneLib.Tests
{
    using System.Collections.Generic;
    using Detail.Battlegrounds;
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public class DarkParadoxGuideTests
    {
        private static object Models(params object[] entries) => new Dictionary<string, object>
        {
            ["m_list"] = new Dictionary<string, object> { ["_size"] = entries.Length, ["_items"] = entries }
        };

        private static object Card(string id, bool banned = false) => new Dictionary<string, object>
        {
            ["m_CardId"] = id,
            ["m_SpellTypes"] = banned ? Models(9, 301) : Models(9),
            ["m_GameTagOverrides"] = Models(
                new Dictionary<string, object> { ["m_GameTag"] = 2, ["m_Value"] = 1 },
                new Dictionary<string, object> { ["m_GameTag"] = 1440, ["m_Value"] = 5 })
        };

        private static GuideMinion Read(params object[] cards) => DarkParadoxGuideReader.Find(new object[]
        {
            new Dictionary<string, object> { ["m_Cards"] = Models(Card("BG36_640"), Card("BG34_320")) },
            new Dictionary<string, object> { ["m_Cards"] = Models(cards) }
        });

        [TestMethod]
        public void ReadsOnlyTheTierOverride()
        {
            var result = Read(Card("BG36_360t4"));
            Assert.AreEqual("BG36_360t4", result.CardId);
            Assert.AreEqual(5, result.Tier);
        }

        [TestMethod]
        public void RejectsAbsentGenericBannedAndMultipleTiles()
        {
            Assert.IsNull(Read());
            Assert.IsNull(Read(Card("BG36_360")));
            Assert.IsNull(Read(Card("BG36_360t4", true)));
            Assert.IsNull(Read(Card("BG36_360t4"), Card("BG36_360t6")));
        }
    }
}
