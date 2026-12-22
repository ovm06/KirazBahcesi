using System.Text;
using KirazBahcesi.Core;
using KirazBahcesi.Models;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KirazBahcesi.Features
{
    /// <summary>
    /// Scene_ParentPanel — Ebeveyn Paneli (yetişkin kilidi arkasında):
    /// - Konu bazlı ustalık yüzdeleri ve sık kullanılan strateji grafiği
    /// - Günlük süre sınırı (10 / 15 / 20 dk / Limitsiz)
    /// - MEB sınıf seçici (1 / 2 / 3. Sınıf TYMM)
    /// - Erişilebilirlik: disleksi dostu yazı tipi, solak modu, renk körlüğü modu (#1D4ED8)
    /// - 2. sınıf+ profilde 0-10'da sürekli temel destek gerekiyorsa tanı koymayan nazik öğretmen paylaşım notu
    /// </summary>
    public class ParentPanelController : MonoBehaviour
    {
        [Header("Özet ve Grafik Metinleri")]
        [SerializeField] private TextMeshProUGUI profileHeaderText;
        [SerializeField] private TextMeshProUGUI masterySummaryText;
        [SerializeField] private TextMeshProUGUI strategyChartText;
        [SerializeField] private GameObject teacherNotePanel;
        [SerializeField] private TextMeshProUGUI teacherNoteText;

        [Header("Ayar Butonları")]
        [SerializeField] private Button btnCycleGrade;
        [SerializeField] private TextMeshProUGUI gradeButtonLabel;
        [SerializeField] private Button btnCycleDailyLimit;
        [SerializeField] private TextMeshProUGUI dailyLimitButtonLabel;

        [Header("Erişilebilirlik Toggle'ları")]
        [SerializeField] private Toggle toggleDyslexiaFont;
        [SerializeField] private Toggle toggleLeftHanded;
        [SerializeField] private Toggle toggleColorblind;

        [Header("Navigasyon")]
        [SerializeField] private Button btnBackMenu;

        private void Start()
        {
            if (ProfileManager.Instance == null) new GameObject("ProfileManager").AddComponent<ProfileManager>();

            if (btnCycleGrade != null) btnCycleGrade.onClick.AddListener(CycleGradeLevel);
            if (btnCycleDailyLimit != null) btnCycleDailyLimit.onClick.AddListener(CycleDailyLimit);
            if (btnBackMenu != null) btnBackMenu.onClick.AddListener(() => SceneManager.LoadScene("Scene_MainMenu"));

            BindAccessibilityToggles();
            RefreshPanel();
        }

        private void BindAccessibilityToggles()
        {
            var profile = ProfileManager.Instance.ActiveProfile;
            if (profile == null) return;

            if (toggleDyslexiaFont != null)
            {
                toggleDyslexiaFont.isOn = profile.Accessibility.DyslexiaFriendlyFont;
                toggleDyslexiaFont.onValueChanged.AddListener(val =>
                {
                    profile.Accessibility.DyslexiaFriendlyFont = val;
                    ProfileManager.Instance.NotifyAccessibilityUpdated();
                });
            }

            if (toggleLeftHanded != null)
            {
                toggleLeftHanded.isOn = profile.Accessibility.LeftHandedMode;
                toggleLeftHanded.onValueChanged.AddListener(val =>
                {
                    profile.Accessibility.LeftHandedMode = val;
                    ProfileManager.Instance.NotifyAccessibilityUpdated();
                });
            }

            if (toggleColorblind != null)
            {
                toggleColorblind.isOn = profile.Accessibility.ColorblindMode;
                toggleColorblind.onValueChanged.AddListener(val =>
                {
                    profile.Accessibility.ColorblindMode = val;
                    ProfileManager.Instance.NotifyAccessibilityUpdated();
                });
            }
        }

        public void RefreshPanel()
        {
            var profile = ProfileManager.Instance.ActiveProfile;
            if (profile == null) return;

            if (profileHeaderText != null)
            {
                int mins = Mathf.FloorToInt(profile.TodayPlayedSeconds / 60f);
                profileHeaderText.text =
                    $"Profil: {profile.DisplayName}  •  Bugün: {mins} dk / {profile.TodayTasksCompleted} görev";
            }

            if (gradeButtonLabel != null)
                gradeButtonLabel.text = profile.GradeLevel.ToTurkishLabel();

            if (dailyLimitButtonLabel != null)
            {
                dailyLimitButtonLabel.text = profile.DailyLimit == DailyLimitOption.Unlimited
                    ? "Günlük Süre: Limitsiz"
                    : $"Günlük Süre: {(int)profile.DailyLimit} dk";
            }

            // Konu bazlı ustalık yüzdeleri
            if (masterySummaryText != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine("<b>Konu Bazlı Ustalık</b>");
                foreach (var m in profile.TopicMasteries)
                {
                    int barLen = Mathf.RoundToInt(m.MasteryPercent / 10f);
                    string bar = new string('■', barLen) + new string('□', 10 - barLen);
                    sb.AppendLine($"{m.Topic.ToTurkishLabel()}: %{m.MasteryPercent:0}  {bar}  (Destek: {m.CurrentScaffold})");
                }
                masterySummaryText.text = sb.ToString();
            }

            // Sık kullanılan strateji grafiği
            if (strategyChartText != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine("<b>Kullanılan Zihinsel Stratejiler</b>");
                int maxCount = 1;
                foreach (var s in profile.StrategyStats)
                    if (s.Count > maxCount) maxCount = s.Count;

                foreach (var s in profile.StrategyStats)
                {
                    if (s.Count == 0 && (int)s.Strategy > 3) continue;
                    int bars = Mathf.RoundToInt((float)s.Count / maxCount * 10f);
                    sb.AppendLine($"{s.Strategy.ToTurkishLabel()}: {new string('█', bars)} ({s.Count})");
                }
                strategyChartText.text = sb.ToString();
            }

            // 2. sınıf+ için tanı koymayan nazik öğretmen paylaşım notu
            bool showNote = ProfileManager.Instance.Adaptive.ShouldShowGentleTeacherNote(profile, out string note);
            if (teacherNotePanel != null) teacherNotePanel.SetActive(showNote);
            if (teacherNoteText != null && showNote) teacherNoteText.text = note;
        }

        private void CycleGradeLevel()
        {
            var profile = ProfileManager.Instance.ActiveProfile;
            int next = ((int)profile.GradeLevel % 3) + 1;
            profile.GradeLevel = (CurriculumLevel)next;
            ProfileManager.Instance.Save();
            RefreshPanel();
        }

        private void CycleDailyLimit()
        {
            var profile = ProfileManager.Instance.ActiveProfile;
            switch (profile.DailyLimit)
            {
                case DailyLimitOption.TenMinutes: profile.DailyLimit = DailyLimitOption.FifteenMinutes; break;
                case DailyLimitOption.FifteenMinutes: profile.DailyLimit = DailyLimitOption.TwentyMinutes; break;
                case DailyLimitOption.TwentyMinutes: profile.DailyLimit = DailyLimitOption.Unlimited; break;
                default: profile.DailyLimit = DailyLimitOption.TenMinutes; break;
            }
            ProfileManager.Instance.Save();
            RefreshPanel();
        }
    }
}
