using System.Collections;
using System.Collections.Generic;
using KirazBahcesi.Core;
using KirazBahcesi.Models;
using KirazBahcesi.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KirazBahcesi.Features
{
    /// <summary>
    /// Scene_TenFrameCrate — Gizli Ahşap Kasa (Kavramsal Subitising + 10'a Tamamlama).
    /// - 2x5 ahşap kasada 1-10 meyve kısa gösterilip yaprak örtüsüyle kapanır.
    /// - GERİ SAYIM SAYACI YOK!
    /// - Flash süresi seçilebilir: 2 sn / 1 sn / 0,5 sn / Hep açık.
    /// - Sınırsız "Tekrar Bak" butonu bulunur.
    /// - Boş gözlerde '?' ile "10'a kaç kaldı?" sorulur.
    /// </summary>
    public class TenFrameController : MonoBehaviour
    {
        [Header("Kasa ve Örtü")]
        [SerializeField] private Transform slotGridParent;
        [SerializeField] private CanvasGroup coverClothGroup;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private TextMeshProUGUI flashDurationLabel;

        [Header("Kontroller")]
        [SerializeField] private Button btnLookAgain;
        [SerializeField] private Button btnCycleFlashDuration;
        [SerializeField] private Button btnToggleMode;
        [SerializeField] private Button btnBackMenu;
        [SerializeField] private Transform numberPadParent;

        [Header("Maskot ve Çözümlü Örnek")]
        [SerializeField] private MascotGuide mascotGuide;
        [SerializeField] private WorkedExamplePlayer workedExample;

        [Header("Görsel Sprite'lar")]
        [SerializeField] private Sprite beadRedSprite;
        [SerializeField] private Sprite beadGreenSprite;
        [SerializeField] private Sprite beadBlueSprite;

        private readonly List<Image> _slotFruits = new List<Image>();
        private readonly List<TextMeshProUGUI> _slotQuestionMarks = new List<TextMeshProUGUI>();
        private MathProblem _currentProblem;
        private bool _askMakeTenMode;
        private bool _isTransitioning;
        private Coroutine _flashRoutine;

        private void Start()
        {
            EnsureManagers();
            if (btnLookAgain != null) btnLookAgain.onClick.AddListener(TriggerLookAgain);
            if (btnCycleFlashDuration != null) btnCycleFlashDuration.onClick.AddListener(CycleFlashDuration);
            if (btnToggleMode != null) btnToggleMode.onClick.AddListener(ToggleMakeTenMode);
            if (btnBackMenu != null) btnBackMenu.onClick.AddListener(() => SceneManager.LoadScene("Scene_MainMenu"));

            BuildTenSlots();
            BuildNumberPad();
            UpdateFlashLabel();
            UpdateModeLabel();
            LoadNextProblem();
        }

        private void EnsureManagers()
        {
            if (ProfileManager.Instance == null) new GameObject("ProfileManager").AddComponent<ProfileManager>();
            if (AudioHelper.Instance == null) new GameObject("AudioHelper").AddComponent<AudioHelper>();
            if (SessionTimer.Instance == null) new GameObject("SessionTimer").AddComponent<SessionTimer>();
        }

        private void BuildTenSlots()
        {
            if (slotGridParent == null) return;
            foreach (Transform c in slotGridParent) Destroy(c.gameObject);
            _slotFruits.Clear();
            _slotQuestionMarks.Clear();

            bool colorblind = ProfileManager.Instance.ActiveProfile != null &&
                              ProfileManager.Instance.ActiveProfile.Accessibility.ColorblindMode;
            Sprite primarySprite = colorblind ? beadBlueSprite : beadRedSprite;

            for (int i = 0; i < 10; i++)
            {
                var cell = new GameObject($"Slot_{i}", typeof(RectTransform), typeof(Image));
                cell.transform.SetParent(slotGridParent, false);
                cell.GetComponent<Image>().color = new Color(0.914f, 0.871f, 0.788f, 1f);

                // Meyve dairesi
                var fruitGo = new GameObject("Fruit", typeof(RectTransform), typeof(Image));
                fruitGo.transform.SetParent(cell.transform, false);
                var frt = fruitGo.GetComponent<RectTransform>();
                frt.anchorMin = new Vector2(0.12f, 0.12f);
                frt.anchorMax = new Vector2(0.88f, 0.88f);
                frt.offsetMin = Vector2.zero;
                frt.offsetMax = Vector2.zero;
                var fImg = fruitGo.GetComponent<Image>();
                Sprite chosen = i < 5 ? primarySprite : beadGreenSprite;
                if (chosen != null)
                {
                    fImg.sprite = chosen;
                    fImg.color = Color.white;
                    fImg.preserveAspect = true;
                }
                else
                {
                    fImg.color = i < 5
                        ? ProfileManager.Instance.GetPrimaryFruitColor()
                        : ProfileManager.Instance.GetSecondaryFruitColor();
                }
                _slotFruits.Add(fImg);

                // Boş gözler için '?' işareti
                var qGo = new GameObject("QMark", typeof(RectTransform), typeof(TextMeshProUGUI));
                qGo.transform.SetParent(cell.transform, false);
                var qrt = qGo.GetComponent<RectTransform>();
                qrt.anchorMin = Vector2.zero;
                qrt.anchorMax = Vector2.one;
                qrt.offsetMin = Vector2.zero;
                qrt.offsetMax = Vector2.zero;
                var tmp = qGo.GetComponent<TextMeshProUGUI>();
                tmp.text = "?";
                tmp.fontSize = 44;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.184f, 0.165f, 0.149f, 0.75f);
                _slotQuestionMarks.Add(tmp);
            }
        }

        private void BuildNumberPad()
        {
            if (numberPadParent == null) return;
            foreach (Transform c in numberPadParent) Destroy(c.gameObject);

            for (int n = 1; n <= 10; n++)
            {
                var go = new GameObject($"Num_{n}", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(numberPadParent, false);
                go.GetComponent<Image>().color = new Color(0.984f, 0.973f, 0.945f, 1f);

                var labelGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelGo.transform.SetParent(go.transform, false);
                var lrt = labelGo.GetComponent<RectTransform>();
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;

                var tmp = labelGo.GetComponent<TextMeshProUGUI>();
                tmp.text = n.ToString();
                tmp.fontSize = 36;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.184f, 0.165f, 0.149f, 1f);

                int captured = n;
                go.GetComponent<Button>().onClick.AddListener(() => SubmitAnswer(captured));
            }
        }

        public void LoadNextProblem()
        {
            _isTransitioning = false;
            var profile = ProfileManager.Instance.ActiveProfile;
            var mastery = profile.GetOrCreateMastery(TopicArea.TenFrameCrate);
            _currentProblem = ProblemGenerator.GenerateTenFrame(profile.GradeLevel, mastery.CurrentScaffold, _askMakeTenMode);

            if (promptText != null) promptText.text = _currentProblem.ShortPrompt;

            // Kasayı doldur (üst sıra 5, alt sıra kalan -> 5'li kavramsal subitising)
            for (int i = 0; i < _slotFruits.Count; i++)
            {
                bool filled = i < _currentProblem.OperandA;
                _slotFruits[i].enabled = filled;
                _slotQuestionMarks[i].enabled = _askMakeTenMode && !filled;
            }

            mascotGuide?.Say(_currentProblem.ShortPrompt, MascotPose.HappyWaving, "tenframe_prompt");
            PlayFlashReveal();
        }

        private void PlayFlashReveal()
        {
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            if (coverClothGroup != null)
            {
                coverClothGroup.alpha = 0f;
                coverClothGroup.blocksRaycasts = false;
            }

            float duration = ProfileManager.Instance.ActiveProfile.GetFlashDurationSeconds();
            if (duration < 0f)
            {
                // "Hep açık" seçeneği: örtü hiç kapanmaz
                yield break;
            }

            yield return new WaitForSeconds(duration);

            if (coverClothGroup != null)
            {
                TweenHelper.FadeCanvasGroup(this, coverClothGroup, 1f, 0.25f);
            }
        }

        /// <summary>
        /// Sınırsız "Tekrar Bak" butonu — çocuğa süre veya deneme baskısı yapmaz.
        /// </summary>
        private void TriggerLookAgain()
        {
            AudioHelper.Instance?.PlayWoodTap();
            mascotGuide?.Say("İstediğin kadar tekrar bakabilirsin!", MascotPose.CuriousThinking);
            PlayFlashReveal();
        }

        private void CycleFlashDuration()
        {
            var acc = ProfileManager.Instance.ActiveProfile.Accessibility;
            acc.TenFrameFlash = (FlashDurationOption)(((int)acc.TenFrameFlash + 1) % 4);
            ProfileManager.Instance.NotifyAccessibilityUpdated();
            UpdateFlashLabel();
            PlayFlashReveal();
        }

        private void ToggleMakeTenMode()
        {
            _askMakeTenMode = !_askMakeTenMode;
            AudioHelper.Instance?.PlayWoodTap();
            UpdateModeLabel();
            LoadNextProblem();
        }

        private void UpdateModeLabel()
        {
            if (btnToggleMode == null) return;
            var lbl = btnToggleMode.GetComponentInChildren<TextMeshProUGUI>();
            if (lbl != null)
                lbl.text = _askMakeTenMode ? "Mod: 10'a Kaç Kaldı?" : "Mod: Kaç Meyve Var?";
        }

        private void UpdateFlashLabel()
        {
            if (flashDurationLabel == null) return;
            var opt = ProfileManager.Instance.ActiveProfile.Accessibility.TenFrameFlash;
            switch (opt)
            {
                case FlashDurationOption.TwoSeconds: flashDurationLabel.text = "Süre: 2 sn"; break;
                case FlashDurationOption.OneSecond: flashDurationLabel.text = "Süre: 1 sn"; break;
                case FlashDurationOption.HalfSecond: flashDurationLabel.text = "Süre: 0,5 sn"; break;
                case FlashDurationOption.AlwaysOpen: flashDurationLabel.text = "Süre: Hep Açık"; break;
            }
        }

        private void SubmitAnswer(int chosen)
        {
            if (_isTransitioning) return;
            var profile = ProfileManager.Instance.ActiveProfile;
            bool isCorrect = chosen == _currentProblem.TargetAnswer;
            var res = ProfileManager.Instance.Adaptive.RecordAttempt(profile, _currentProblem, isCorrect);
            ProfileManager.Instance.Save();

            if (res.IsCorrect)
            {
                _isTransitioning = true;
                if (coverClothGroup != null) TweenHelper.FadeCanvasGroup(this, coverClothGroup, 0f, 0.2f);
                AudioHelper.Instance?.PlaySuccessChime();
                profile.RecordStrategyUsage(_askMakeTenMode ? StrategyType.Make10 : StrategyType.ConceptualSubitising);
                SessionTimer.Instance?.NotifyTaskCompleted();
                mascotGuide?.Say(res.GentleFeedback, MascotPose.ProudHoldingCherry);
                Invoke(nameof(LoadNextProblem), 1.2f);
            }
            else if (workedExample != null)
            {
                if (coverClothGroup != null) coverClothGroup.alpha = 0f;
                workedExample.Play(_currentProblem, mascotGuide, () =>
                {
                    mascotGuide?.Say("Kasaya tekrar bakıp deneyebilirsin!", MascotPose.HappyWaving);
                    PlayFlashReveal();
                });
            }
        }
    }
}
