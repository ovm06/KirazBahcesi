using KirazBahcesi.Core;
using KirazBahcesi.Models;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KirazBahcesi.UI
{
    /// <summary>
    /// Ana bahçe menüsü:
    /// - En fazla 5 çocuk profili arasında geçiş / yeni profil ekleme
    /// - 5 eğitsel oyun sahnesine giriş
    /// - Affedici haftalık hedef ve solmayan çiçek göstergesi
    /// - Yetişkin kilidi ile Ebeveyn Paneli'ne geçiş
    /// - Günlük süre / 10 görev sonunda akşam ışığında nazik kapanış ekranı
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Profil ve Durum")]
        [SerializeField] private TextMeshProUGUI activeProfileLabel;
        [SerializeField] private TextMeshProUGUI gardenProgressLabel;
        [SerializeField] private MascotGuide mascotGuide;

        [Header("5 Oyun Sahnesi Butonları")]
        [SerializeField] private Button btnRekenrek;
        [SerializeField] private Button btnTenFrame;
        [SerializeField] private Button btnSakuranbo;
        [SerializeField] private Button btnGardenScale;
        [SerializeField] private Button btnGardenPath;

        [Header("Profil & Ebeveyn Kilidi")]
        [SerializeField] private Button btnSwitchProfile;
        [SerializeField] private Button btnAddProfile;
        [SerializeField] private Button btnParentLock;

        [Header("Yetişkin Kilidi Modalı")]
        [SerializeField] private GameObject adultGatePanel;
        [SerializeField] private TextMeshProUGUI adultGateQuestionText;
        [SerializeField] private TMP_InputField adultGateInput;
        [SerializeField] private Button btnAdultGateSubmit;
        [SerializeField] private Button btnAdultGateCancel;

        [Header("Akşam Kapanış Ekranı")]
        [SerializeField] private GameObject duskWindDownPanel;
        [SerializeField] private TextMeshProUGUI duskSummaryText;
        [SerializeField] private Button btnDuskContinue;

        private int _adultGateExpectedAnswer;
        private int _gateA;
        private int _gateB;

        private void Start()
        {
            EnsureCoreSingletons();
            BindButtons();

            if (SessionTimer.Instance != null)
            {
                SessionTimer.Instance.OnGentleWindDownReached += ShowDuskWindDown;
            }

            if (adultGatePanel != null) adultGatePanel.SetActive(false);
            if (duskWindDownPanel != null) duskWindDownPanel.SetActive(false);

            RefreshUI();
            if (mascotGuide != null)
                mascotGuide.Say("Kiraz Bahçesi'ne hoş geldin! Hangi oyuna bakalım?", MascotPose.HappyWaving);

            if (SessionTimer.Instance != null && SessionTimer.Instance.PendingWindDown)
                ShowDuskWindDown();
        }

        private void OnDestroy()
        {
            if (SessionTimer.Instance != null)
                SessionTimer.Instance.OnGentleWindDownReached -= ShowDuskWindDown;
        }

        private void EnsureCoreSingletons()
        {
            if (ProfileManager.Instance == null)
                new GameObject("ProfileManager").AddComponent<ProfileManager>();
            if (SessionTimer.Instance == null)
                new GameObject("SessionTimer").AddComponent<SessionTimer>();
            if (AudioHelper.Instance == null)
                new GameObject("AudioHelper").AddComponent<AudioHelper>();
        }

        private void BindButtons()
        {
            if (btnRekenrek != null) btnRekenrek.onClick.AddListener(() => LoadScene("Scene_RekenrekBranch"));
            if (btnTenFrame != null) btnTenFrame.onClick.AddListener(() => LoadScene("Scene_TenFrameCrate"));
            if (btnSakuranbo != null) btnSakuranbo.onClick.AddListener(() => LoadScene("Scene_SakuranboTree"));
            if (btnGardenScale != null) btnGardenScale.onClick.AddListener(() => LoadScene("Scene_GardenScale"));
            if (btnGardenPath != null) btnGardenPath.onClick.AddListener(() => LoadScene("Scene_GardenPath"));

            if (btnSwitchProfile != null) btnSwitchProfile.onClick.AddListener(CycleProfile);
            if (btnAddProfile != null) btnAddProfile.onClick.AddListener(AddNewProfile);
            if (btnParentLock != null) btnParentLock.onClick.AddListener(OpenAdultGate);

            if (btnAdultGateSubmit != null) btnAdultGateSubmit.onClick.AddListener(VerifyAdultGate);
            if (btnAdultGateCancel != null) btnAdultGateCancel.onClick.AddListener(() => adultGatePanel.SetActive(false));
            if (btnDuskContinue != null) btnDuskContinue.onClick.AddListener(() =>
            {
                SessionTimer.Instance?.DismissWindDownForToday();
                if (duskWindDownPanel != null) duskWindDownPanel.SetActive(false);
            });
        }

        public void RefreshUI()
        {
            var profile = ProfileManager.Instance?.ActiveProfile;
            if (profile == null) return;

            if (activeProfileLabel != null)
                activeProfileLabel.text = $"{profile.DisplayName}  •  {profile.GradeLevel.ToTurkishLabel()}";

            if (gardenProgressLabel != null)
            {
                string freezeInfo = profile.StreakFreezeAvailable ? "Seri Dondurma Hazır" : "Bahçe Çiçekleri Güvende";
                gardenProgressLabel.text =
                    $"Haftalık Hedef: {profile.ActiveDaysThisWeek}/{profile.WeeklyGoalDays} gün  •  " +
                    $"Açan Çiçek: {profile.GardenFlowersBloomed}  •  {freezeInfo}";
            }

            if (btnAddProfile != null)
                btnAddProfile.interactable = ProfileManager.Instance.CanAddProfile;
        }

        private void CycleProfile()
        {
            var pm = ProfileManager.Instance;
            if (pm == null || pm.Store.Profiles.Count <= 1) return;
            int idx = pm.Store.Profiles.FindIndex(p => p.ProfileId == pm.ActiveProfile.ProfileId);
            int next = (idx + 1) % pm.Store.Profiles.Count;
            pm.SelectProfile(pm.Store.Profiles[next].ProfileId);
            AudioHelper.Instance?.PlayWoodTap();
            RefreshUI();
        }

        private void AddNewProfile()
        {
            var pm = ProfileManager.Instance;
            if (pm == null || !pm.CanAddProfile) return;
            int count = pm.Store.Profiles.Count + 1;
            pm.CreateProfile($"Bahçıvan {count}", 7, CurriculumLevel.Grade1_TYMM);
            AudioHelper.Instance?.PlaySuccessChime();
            RefreshUI();
        }

        private void OpenAdultGate()
        {
            if (adultGatePanel == null)
            {
                LoadScene("Scene_ParentPanel");
                return;
            }

            _gateA = Random.Range(6, 10);
            _gateB = Random.Range(4, 9);
            _adultGateExpectedAnswer = _gateA * _gateB;
            if (adultGateQuestionText != null)
                adultGateQuestionText.text = $"Ebeveyn Kilidi: {_gateA} × {_gateB} kaçtır?";
            if (adultGateInput != null)
                adultGateInput.text = string.Empty;

            adultGatePanel.SetActive(true);
            adultGatePanel.transform.SetAsLastSibling();
        }

        private void VerifyAdultGate()
        {
            if (adultGateInput != null && int.TryParse(adultGateInput.text.Trim(), out int ans) && ans == _adultGateExpectedAnswer)
            {
                adultGatePanel.SetActive(false);
                LoadScene("Scene_ParentPanel");
            }
            else if (adultGateQuestionText != null)
            {
                adultGateQuestionText.text = $"Tekrar deneyin: {_gateA} × {_gateB} kaçtır?";
            }
        }

        private void ShowDuskWindDown()
        {
            if (duskWindDownPanel == null) return;
            var profile = ProfileManager.Instance?.ActiveProfile;
            if (duskSummaryText != null && profile != null)
            {
                duskSummaryText.text =
                    $"Bugün bahçede harika çalıştın, {profile.DisplayName}!\n" +
                    $"Tamamlanan görev: {profile.TodayTasksCompleted}  •  Açan çiçekler hiç solmayacak.\n" +
                    "Şimdi biraz dinlenme zamanı.";
            }
            duskWindDownPanel.SetActive(true);
        }

        private void LoadScene(string sceneName)
        {
            AudioHelper.Instance?.PlayWoodTap();
            SceneManager.LoadScene(sceneName);
        }
    }
}
