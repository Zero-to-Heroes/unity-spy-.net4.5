namespace HackF5.UnitySpy.HearthstoneLib.Detail.Battlegrounds
{
    using System;
    using System.Collections.Generic;

    // Dark Paradox has a different Dark Gift, stats and Tavern Tier each game.
    public sealed class GuideMinion
    {
        public string CardId { get; set; }
        public int? Tier { get; set; }
    }

    // One instance per HearthstoneImage. Read only the public guide's display models.
    internal sealed class DarkParadoxGuideReader
    {
        private const int BannedSpellType = 301;
        private const int TechLevel = 1440;
        private Tuple<IntPtr, IntPtr, int> lastGuide;
        private GuideMinion lastResult;

        internal GuideMinion Read(HearthstoneImage image, object gameState)
        {
            try
            {
                if (gameState == null) return null;
                dynamic manager = image["BattlegroundsMinionGalleryManager"]?["s_instance"];
                if (manager == null || manager["m_loading"] || manager["m_pucksLoading"] != 0) return null;
                dynamic tiles = manager["m_guideTileDataModels"]["m_list"];
                if (tiles["_size"] == 0) return null;
                var key = Tuple.Create((IntPtr)((dynamic)gameState).Address, (IntPtr)tiles.Address, (int)tiles["_version"]);
                lock (this)
                {
                    if (key.Equals(lastGuide)) return lastResult;
                    var result = Find(Entries((object)tiles));
                    lastGuide = key;
                    lastResult = result;
                    Logger.Log("[bg-guide] Dark Paradox: " + (result?.CardId ?? "no unique available card"));
                    return result;
                }
            }
            catch (Exception e)
            {
                // A missing or partially initialized guide must not interrupt leaderboard reads.
                Logger.Log("[bg-guide] Unavailable: " + e.GetType().Name);
                return null;
            }
        }

        internal static GuideMinion Find(IEnumerable<dynamic> tiles)
        {
            GuideMinion result = null;
            foreach (dynamic tile in tiles)
            {
                foreach (dynamic card in Entries((object)tile["m_Cards"]["m_list"]))
                {
                    string id = card["m_CardId"];
                    if (string.IsNullOrEmpty(id)) return null;
                    if (!id.StartsWith("BG36_360", StringComparison.Ordinal)) continue;
                    if (result != null || id == "BG36_360") return null;
                    foreach (int type in Entries((object)card["m_SpellTypes"]["m_list"]))
                    {
                        if (type == BannedSpellType) return null;
                    }
                    result = new GuideMinion { CardId = id };
                    foreach (dynamic tag in Entries((object)card["m_GameTagOverrides"]["m_list"]))
                    {
                        if (tag["m_GameTag"] != TechLevel) continue;
                        if (result.Tier.HasValue) return null;
                        result.Tier = tag["m_Value"];
                    }
                }
            }
            return result;
        }

        private static IEnumerable<dynamic> Entries(dynamic list)
        {
            int count = list["_size"];
            if (count < 0 || count > 512) throw new InvalidOperationException("Unexpected guide size");
            dynamic items = list["_items"];
            for (int i = 0; i < count; i++) yield return items[i];
        }
    }
}
