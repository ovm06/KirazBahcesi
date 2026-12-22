using System;
using System.Collections.Generic;

namespace KirazBahcesi.Models
{
    [Serializable]
    public enum FlashDurationOption
    {
        TwoSeconds = 0,     // 2 sn
        OneSecond = 1,      // 1 sn
        HalfSecond = 2,     // 0,5 sn
        AlwaysOpen = 3      // Hep açık
    }

    [Serializable]
    public enum DailyLimitOption
    {
        TenMinutes = 10,
        FifteenMinutes = 15,
        TwentyMinutes = 20,
        Unlimited = 0
    }

    [Serializable]
    public class TopicMasteryData
    {
        public TopicArea Topic;
        public ScaffoldLevel CurrentScaffold = ScaffoldLevel.FullConcrete;
        public int ConsecutiveCorrect;
        public int TotalAttempts;
        public int TotalCorrect;
        public int Level0BasicSupportCount; // 0-10 arası en temel görsel desteğe ihtiyaç sayısı

        public float MasteryPercent => TotalAttempts <= 0 ? 0f : (float)TotalCorrect / TotalAttempts * 100f;
    }

    [Serializable]
    public class StrategyStat
    {
        public StrategyType Strategy;
        public int Count;
    }

    [Serializable]
    public class AccessibilitySettings
    {
        public bool DyslexiaFriendlyFont;
        public bool LeftHandedMode;
        public bool ColorblindMode; // true -> kiraz kırmızısı yerine kobalt #1D4ED8
        public FlashDurationOption TenFrameFlash = FlashDurationOption.TwoSeconds;
    }

    /// <summary>
    /// En fazla 5 çocuk profili için çevrimdışı JSON kayıt modeli.
    /// </summary>
    [Serializable]
    public class ChildProfile
    {
        public string ProfileId;
        public string DisplayName;
        public int AgeYears = 7;
        public CurriculumLevel GradeLevel = CurriculumLevel.Grade1_TYMM;
        public DailyLimitOption DailyLimit = DailyLimitOption.FifteenMinutes;
        public AccessibilitySettings Accessibility = new AccessibilitySettings();

        // Affedici motivasyon: haftalık esnek hedef (4 gün), solmayan bitkiler ve seri dondurma
        public int WeeklyGoalDays = 4;
        public int ActiveDaysThisWeek;
        public string LastPlayedIsoDate = "";
        public bool StreakFreezeAvailable = true;
        public int GardenFlowersBloomed;

        // Günlük sayaçlar (süre baskısı olmadan yalnızca nazik akşam kapanışı için)
        public float TodayPlayedSeconds;
        public int TodayTasksCompleted;

        public List<TopicMasteryData> TopicMasteries = new List<TopicMasteryData>();
        public List<StrategyStat> StrategyStats = new List<StrategyStat>();

        public static ChildProfile CreateDefault(string name, int age = 7, CurriculumLevel grade = CurriculumLevel.Grade1_TYMM)
        {
            var profile = new ChildProfile
            {
                ProfileId = Guid.NewGuid().ToString("N"),
                DisplayName = string.IsNullOrWhiteSpace(name) ? "Küçük Bahçıvan" : name.Trim(),
                AgeYears = age,
                GradeLevel = grade,
                LastPlayedIsoDate = DateTime.Now.ToString("yyyy-MM-dd")
            };

            foreach (TopicArea area in Enum.GetValues(typeof(TopicArea)))
            {
                profile.TopicMasteries.Add(new TopicMasteryData { Topic = area });
            }

            foreach (StrategyType st in Enum.GetValues(typeof(StrategyType)))
            {
                profile.StrategyStats.Add(new StrategyStat { Strategy = st, Count = 0 });
            }

            return profile;
        }

        public TopicMasteryData GetOrCreateMastery(TopicArea topic)
        {
            for (int i = 0; i < TopicMasteries.Count; i++)
            {
                if (TopicMasteries[i].Topic == topic) return TopicMasteries[i];
            }

            var created = new TopicMasteryData { Topic = topic };
            TopicMasteries.Add(created);
            return created;
        }

        public void RecordStrategyUsage(StrategyType strategy)
        {
            for (int i = 0; i < StrategyStats.Count; i++)
            {
                if (StrategyStats[i].Strategy == strategy)
                {
                    StrategyStats[i].Count++;
                    return;
                }
            }

            StrategyStats.Add(new StrategyStat { Strategy = strategy, Count = 1 });
        }

        public float GetFlashDurationSeconds()
        {
            switch (Accessibility.TenFrameFlash)
            {
                case FlashDurationOption.TwoSeconds: return 2.0f;
                case FlashDurationOption.OneSecond: return 1.0f;
                case FlashDurationOption.HalfSecond: return 0.5f;
                case FlashDurationOption.AlwaysOpen: return -1f;
                default: return 2.0f;
            }
        }
    }

    [Serializable]
    public class ProfileStoreData
    {
        public string ActiveProfileId;
        public List<ChildProfile> Profiles = new List<ChildProfile>();
    }
}
