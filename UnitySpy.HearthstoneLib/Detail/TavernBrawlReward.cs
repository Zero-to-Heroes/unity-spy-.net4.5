namespace HackF5.UnitySpy.HearthstoneLib.Detail
{
    using HackF5.UnitySpy.HearthstoneLib.Detail.DungeonInfo;

    public sealed class TavernBrawlReward
    {
        public int SeasonId { get; set; }
        public int ScenarioId { get; set; }
        public int RewardType { get; set; }
        public int RewardTrigger { get; set; }
        public int Quota { get; set; }
        public int Progress { get; set; }
        public bool Accessible { get; set; }
    }

    internal sealed class TavernBrawlRewardReader
    {
        private System.IntPtr lastRecord;
        private int lastSeason;

        // A season update without MyRecord leaves the old record in m_playerRecords.
        // Its address is used only for identity within this MindVision instance.
        internal bool IsCurrentRecord(int season, System.IntPtr record)
        {
            if (record == System.IntPtr.Zero || season <= 0 || (lastRecord == record && lastSeason != season))
            {
                return false;
            }

            lastRecord = record;
            lastSeason = season;
            return true;
        }

        public TavernBrawlReward Read(HearthstoneImage image)
        {
            // BRAWL_TYPE_TAVERN_BRAWL, independent of the currently selected mode (e.g. Fireside).
            const int standard = 1;
            var manager = image.GetService("TavernBrawlManager");
            var mission = manager?["m_missions"]?[standard];
            var record = manager?["m_playerRecords"]?[standard];
            var season = mission?["<tavernBrawlSpec>k__BackingField"]?["<GameContentSeason>k__BackingField"];
            if (season == null || record == null || (int)record["_BrawlType"] != standard ||
                !(bool)season["HasEndSecondsFromNow"] || (ulong)season["_EndSecondsFromNow"] == 0)
            {
                return null;
            }

            int seasonId = season["<SeasonId>k__BackingField"];
            if (!IsCurrentRecord(seasonId, ((IManagedObjectInstance)record).Address))
            {
                return null;
            }

            var scenarios = season["_Scenarios"];
            if (scenarios == null || (int)scenarios["_size"] != 1)
            {
                return null;
            }

            var scenario = scenarios["_items"][0];
            // Session chests and Heroic runs have different reward semantics.
            if ((int)scenario["_BrawlMode"] != 0 || (int)scenario["_MaxWins"] != 0 || (int)scenario["_MaxLosses"] != 0)
            {
                return null;
            }

            return new TavernBrawlReward
            {
                SeasonId = seasonId,
                ScenarioId = (int)scenario["<ScenarioId>k__BackingField"],
                RewardType = (int)scenario["_RewardType"],
                RewardTrigger = (int)scenario["_RewardTrigger"],
                Quota = (int)scenario["_RewardTriggerQuota"],
                Progress = (int)record["<RewardProgress>k__BackingField"],
                Accessible = IsAccessible(image),
            };
        }

        private static bool IsAccessible(HearthstoneImage image)
        {
            var games = image.GetNetCacheService("NetCacheFeatures")?["<Games>k__BackingField"];
            var profile = image.GetNetCacheService("NetCacheProfileProgress");
            if (games == null || !(bool)games["<TavernBrawl>k__BackingField"] || profile == null ||
                (!(bool)profile["<TutorialComplete>k__BackingField"] && (int)profile["<CampaignProgress>k__BackingField"] < 3))
            {
                return false;
            }

            const int playerFlags = 671;
            const int unlockedTavernBrawl = 1017;
            var saves = image["GameSaveDataManager"]?["s_instance"]?["m_gameSaveDataMapByKey"];
            if (saves == null)
            {
                return false;
            }

            int index = DungeonInfoReader.GetKeyIndex(saves, playerFlags);
            return index >= 0 && DungeonInfoReader.ExtractValue(saves["valueSlots"][index], unlockedTavernBrawl) == 1;
        }
    }
}
