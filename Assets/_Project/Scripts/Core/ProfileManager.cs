using System;
using System.IO;
using KirazBahcesi.Models;
using UnityEngine;

namespace KirazBahcesi.Core
{
    /// <summary>
    /// En fazla 5 çocuk profilini, adaptif ustalık verilerini, günlük süre sayaçlarını
    /// ve ebeveyn/erişilebilirlik ayarlarını tamamen çevrimdışı olarak
    /// Application.persistentDataPath altında JSON olarak yönetir.
    /// </summary>
    public class ProfileManager : MonoBehaviour
    {
        public const int MaxProfiles = 5;
        private const string SaveFileName = "kiraz_bahcesi_profiles.json";

        public static ProfileManager Instance { get; private set; }

        public event Action<ChildProfile> OnActiveProfileChanged;
        public event Action<AccessibilitySettings> OnAccessibilityChanged;

        public ProfileStoreData Store { get; private set; }
        public ChildProfile ActiveProfile { get; private set; }
        public AdaptiveEngine Adaptive { get; private set; } = new AdaptiveEngine();

        private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureTurkishTmpFallback();
            LoadOrInitialize();
        }

        private static bool _turkishFallbackRegistered;

        private static void EnsureTurkishTmpFallback()
        {
            if (_turkishFallbackRegistered) return;
            _turkishFallbackRegistered = true;

            try
            {
                var osFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Segoe UI", "Arial", "Roboto", "Noto Sans", "DejaVu Sans", "Helvetica" }, 48);
                if (osFont == null) return;

                var tmpFont = TMPro.TMP_FontAsset.CreateFontAsset(osFont);
                if (tmpFont == null) return;

                if (TMPro.TMP_Settings.fallbackFontAssets == null)
                    TMPro.TMP_Settings.fallbackFontAssets = new System.Collections.Generic.List<TMPro.TMP_FontAsset>();

                TMPro.TMP_Settings.fallbackFontAssets.Insert(0, tmpFont);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ProfileManager] Türkçe TMP fallback fontu oluşturulamadı: {ex.Message}");
            }
        }

        public void LoadOrInitialize()
        {
            if (File.Exists(SavePath))
            {
                try
                {
                    string json = File.ReadAllText(SavePath);
                    Store = JsonUtility.FromJson<ProfileStoreData>(json);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[ProfileManager] Kayıt okunamadı, yeni profil oluşturuluyor: {ex.Message}");
                    Store = null;
                }
            }

            if (Store == null || Store.Profiles == null || Store.Profiles.Count == 0)
            {
                Store = new ProfileStoreData();
                var starter = ChildProfile.CreateDefault("Bahçıvan 1", 7, CurriculumLevel.Grade1_TYMM);
                Store.Profiles.Add(starter);
                Store.ActiveProfileId = starter.ProfileId;
                Save();
            }

            SelectProfile(Store.ActiveProfileId);
            if (ActiveProfile == null && Store.Profiles.Count > 0)
            {
                SelectProfile(Store.Profiles[0].ProfileId);
            }
        }

        public bool CanAddProfile => Store != null && Store.Profiles.Count < MaxProfiles;

        public ChildProfile CreateProfile(string name, int age, CurriculumLevel grade)
        {
            if (!CanAddProfile) return null;
            var profile = ChildProfile.CreateDefault(name, age, grade);
            Store.Profiles.Add(profile);
            SelectProfile(profile.ProfileId);
            Save();
            return profile;
        }

        public bool DeleteProfile(string profileId)
        {
            if (Store == null || Store.Profiles.Count <= 1) return false;
            int idx = Store.Profiles.FindIndex(p => p.ProfileId == profileId);
            if (idx < 0) return false;
            Store.Profiles.RemoveAt(idx);
            if (Store.ActiveProfileId == profileId)
            {
                SelectProfile(Store.Profiles[0].ProfileId);
            }
            Save();
            return true;
        }

        public void SelectProfile(string profileId)
        {
            if (Store == null) return;
            var found = Store.Profiles.Find(p => p.ProfileId == profileId);
            if (found == null) return;

            ActiveProfile = found;
            Store.ActiveProfileId = found.ProfileId;
            RolloverDailyAndWeeklyCounters(ActiveProfile);
            Save();

            OnActiveProfileChanged?.Invoke(ActiveProfile);
            OnAccessibilityChanged?.Invoke(ActiveProfile.Accessibility);
        }

        public void NotifyAccessibilityUpdated()
        {
            Save();
            if (ActiveProfile != null)
            {
                OnAccessibilityChanged?.Invoke(ActiveProfile.Accessibility);
            }
        }

        /// <summary>
        /// Affedici motivasyon: yeni güne geçildiğinde günlük sayaç sıfırlanır,
        /// haftalık aktif gün artırılır; gün kaçırıldığında sert sıfırlama yerine seri dondurma kullanılır.
        /// </summary>
        private void RolloverDailyAndWeeklyCounters(ChildProfile profile)
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (profile.LastPlayedIsoDate == today) return;

            if (DateTime.TryParse(profile.LastPlayedIsoDate, out var lastDate))
            {
                double gapDays = (DateTime.Now.Date - lastDate.Date).TotalDays;
                if (gapDays > 7)
                {
                    // Yeni hafta: haftalık hedef yenilenir, bahçedeki çiçekler asla solmaz!
                    profile.ActiveDaysThisWeek = 1;
                    profile.StreakFreezeAvailable = true;
                }
                else if (gapDays >= 2 && profile.StreakFreezeAvailable)
                {
                    // Seri dondurma devreye girer (cezalandırma yok)
                    profile.StreakFreezeAvailable = false;
                    profile.ActiveDaysThisWeek = Mathf.Min(7, profile.ActiveDaysThisWeek + 1);
                }
                else
                {
                    profile.ActiveDaysThisWeek = Mathf.Min(7, profile.ActiveDaysThisWeek + 1);
                }
            }
            else
            {
                profile.ActiveDaysThisWeek = 1;
            }

            profile.TodayPlayedSeconds = 0f;
            profile.TodayTasksCompleted = 0;
            profile.LastPlayedIsoDate = today;
        }

        public void Save()
        {
            if (Store == null) return;
            try
            {
                string json = JsonUtility.ToJson(Store, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ProfileManager] JSON kaydetme hatası: {ex.Message}");
            }
        }

        public Color GetPrimaryFruitColor()
        {
            bool cb = ActiveProfile != null && ActiveProfile.Accessibility.ColorblindMode;
            // Kiraz kırmızısı #C83E4D veya renk körlüğü modu kobalt #1D4ED8
            return cb
                ? new Color(0.114f, 0.306f, 0.847f, 1f)
                : new Color(0.784f, 0.243f, 0.302f, 1f);
        }

        public Color GetSecondaryFruitColor()
        {
            // Yaprak zümrüt #0F766E
            return new Color(0.059f, 0.463f, 0.431f, 1f);
        }
    }
}
