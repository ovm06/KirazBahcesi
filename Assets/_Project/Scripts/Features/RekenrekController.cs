using System.Collections.Generic;
using KirazBahcesi.Core;
using KirazBahcesi.Models;
using KirazBahcesi.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KirazBahcesi.Features
{
    /// <summary>
    /// Scene_RekenrekBranch — Tek İtiş Meyve Dalı (İngiltere DfE/NCETM One-Push tekniği).
    /// İki paralel dal: her dalda 5 kırmızı (veya renk körü modunda kobalt) + 5 yeşil meyve = 20.
    /// Çocuk meyveleri tek tek değil, bir meyveye dokunup/kaydırarak solundaki grubu tek itişte kaydırır.
    /// İleri aşamada yaprak örtüsü (cover_cloth) ile kalan tahmin edilir.
    /// </summary>
    public class RekenrekController : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private RectTransform rackRoot;
        [SerializeField] private RectTransform topRowContainer;
        [SerializeField] private RectTransform bottomRowContainer;
        [SerializeField] private RectTransform coverClothRect;
        [SerializeField] private TextMeshProUGUI targetNumberText;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private TextMeshProUGUI currentCountHintText;
        [SerializeField] private Button btnCheck;
        [SerializeField] private Button btnMoreVisualHelp;
        [SerializeField] private Button btnBackMenu;
        [SerializeField] private MascotGuide mascotGuide;
        [SerializeField] private WorkedExamplePlayer workedExample;
        [SerializeField] private Transform coverEstimateButtonRow;

        [Header("Görsel Sprite'lar")]
        [SerializeField] private Sprite beadRedSprite;
        [SerializeField] private Sprite beadGreenSprite;
        [SerializeField] private Sprite beadBlueSprite;

        private readonly List<RectTransform> _topBeads = new List<RectTransform>();
        private readonly List<RectTransform> _bottomBeads = new List<RectTransform>();
        private int _topLeftCount;
        private int _bottomLeftCount;
        private MathProblem _currentProblem;
        private bool _leftHanded;
        private bool _isTransitioning;

        private const float BeadSize = 68f;
        private const float BeadSpacing = 74f;
        private const float RowHalfWidth = 420f;

        private void Start()
        {
            EnsureManagers();
            if (btnCheck != null) btnCheck.onClick.AddListener(CheckOnePushAnswer);
            if (btnMoreVisualHelp != null) btnMoreVisualHelp.onClick.AddListener(RequestVisualHelp);
            if (btnBackMenu != null) btnBackMenu.onClick.AddListener(() => SceneManager.LoadScene("Scene_MainMenu"));

            BuildBeads();
            ApplyAccessibility();
            LoadNextProblem();
        }

        private void EnsureManagers()
        {
            if (ProfileManager.Instance == null) new GameObject("ProfileManager").AddComponent<ProfileManager>();
            if (AudioHelper.Instance == null) new GameObject("AudioHelper").AddComponent<AudioHelper>();
            if (SessionTimer.Instance == null) new GameObject("SessionTimer").AddComponent<SessionTimer>();
        }

        private void BuildBeads()
        {
            CreateRowBeads(topRowContainer, _topBeads, true);
            CreateRowBeads(bottomRowContainer, _bottomBeads, false);
        }

        private void CreateRowBeads(RectTransform parent, List<RectTransform> list, bool isTopRow)
        {
            if (parent == null) return;
            list.Clear();
            bool colorblind = ProfileManager.Instance.ActiveProfile != null &&
                              ProfileManager.Instance.ActiveProfile.Accessibility.ColorblindMode;
            Sprite primarySprite = colorblind ? beadBlueSprite : beadRedSprite;
            Color primaryColor = ProfileManager.Instance.GetPrimaryFruitColor();
            Color secondaryColor = ProfileManager.Instance.GetSecondaryFruitColor();

            for (int i = 0; i < 10; i++)
            {
                var go = new GameObject($"Bead_{(isTopRow ? "T" : "B")}_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(parent, false);
                var rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(BeadSize, BeadSize);

                var img = go.GetComponent<Image>();
                Sprite chosenSprite = i < 5 ? primarySprite : beadGreenSprite;
                if (chosenSprite != null)
                {
                    img.sprite = chosenSprite;
                    img.color = Color.white;
                    img.preserveAspect = true;
                }
                else
                {
                    img.color = i < 5 ? primaryColor : secondaryColor;
                }

                int beadIndex = i;
                var btn = go.GetComponent<Button>();
                btn.onClick.AddListener(() => OnBeadOnePushClicked(isTopRow, beadIndex));

                // Sürükleme (drag) desteği — fare ve dokunmatik eşit akıcılıkta
                var trigger = go.AddComponent<EventTrigger>();
                var dragEntry = new EventTrigger.Entry { eventID = EventTriggerType.EndDrag };
                dragEntry.callback.AddListener(_ => OnBeadOnePushClicked(isTopRow, beadIndex));
                trigger.triggers.Add(dragEntry);

                list.Add(rt);
            }
        }

        private void ApplyAccessibility()
        {
            var profile = ProfileManager.Instance?.ActiveProfile;
            if (profile == null) return;
            _leftHanded = profile.Accessibility.LeftHandedMode;
            if (rackRoot != null)
            {
                rackRoot.localScale = new Vector3(_leftHanded ? -1f : 1f, 1f, 1f);
            }
        }

        public void LoadNextProblem()
        {
            _isTransitioning = false;
            var profile = ProfileManager.Instance.ActiveProfile;
            var mastery = profile.GetOrCreateMastery(TopicArea.RekenrekBranch);
            _currentProblem = ProblemGenerator.GenerateRekenrek(profile.GradeLevel, mastery.CurrentScaffold);

            if (targetNumberText != null) targetNumberText.text = _currentProblem.DisplayExpression;
            if (promptText != null) promptText.text = _currentProblem.ShortPrompt;

            bool isCoverMode = _currentProblem.Kind == ProblemKind.RekenrekCoverEstimate;
            if (coverClothRect != null)
            {
                coverClothRect.gameObject.SetActive(isCoverMode);
                if (isCoverMode) coverClothRect.SetAsLastSibling();
            }
            if (btnCheck != null) btnCheck.gameObject.SetActive(!isCoverMode);
            if (coverEstimateButtonRow != null) coverEstimateButtonRow.gameObject.SetActive(isCoverMode);

            if (isCoverMode)
            {
                int vis = _currentProblem.OperandB;
                _topLeftCount = Mathf.Min(10, vis);
                _bottomLeftCount = Mathf.Max(0, vis - 10);
                RefreshBeadPositions(false);
                PopulateCoverEstimateButtons();
            }
            else
            {
                _topLeftCount = 0;
                _bottomLeftCount = 0;
                RefreshBeadPositions(false);
            }

            UpdateScaffoldVisuals(mastery.CurrentScaffold);
            mascotGuide?.Say(_currentProblem.ShortPrompt, MascotPose.GentlyPointingLeft, "rekenrek_prompt");
        }

        /// <summary>
        /// "One-Push" (Tek İtiş): Çocuk sağdaki i. meyveye dokunduğunda o meyve ve solundakiler
        /// tek hamlede sola kayar; soldaki bir meyveye dokunduğunda ise o ve sağındakiler geri kayar.
        /// </summary>
        private void OnBeadOnePushClicked(bool isTopRow, int beadIndex)
        {
            if (_isTransitioning) return;
            if (_currentProblem != null && _currentProblem.Kind == ProblemKind.RekenrekCoverEstimate)
                return;

            int current = isTopRow ? _topLeftCount : _bottomLeftCount;
            int nextCount = beadIndex >= current ? beadIndex + 1 : beadIndex;

            if (isTopRow) _topLeftCount = nextCount;
            else _bottomLeftCount = nextCount;

            AudioHelper.Instance?.PlayWoodTap();
            RefreshBeadPositions(true);
        }

        private void RefreshBeadPositions(bool animate)
        {
            PositionRow(_topBeads, _topLeftCount, animate);
            PositionRow(_bottomBeads, _bottomLeftCount, animate);

            int total = _topLeftCount + _bottomLeftCount;
            if (currentCountHintText != null)
            {
                var scaffold = ProfileManager.Instance.ActiveProfile.GetOrCreateMastery(TopicArea.RekenrekBranch).CurrentScaffold;
                currentCountHintText.text = scaffold <= ScaffoldLevel.StructuredFiveTen
                    ? $"Soldaki meyveler: {total}"
                    : "Grupça kaydır ve kontrol et";
            }
        }

        private void PositionRow(List<RectTransform> beads, int leftCount, bool animate)
        {
            for (int i = 0; i < beads.Count; i++)
            {
                float targetX;
                if (i < leftCount)
                {
                    targetX = -RowHalfWidth + i * BeadSpacing;
                }
                else
                {
                    int rightIdx = beads.Count - 1 - i;
                    targetX = RowHalfWidth - rightIdx * BeadSpacing;
                }

                Vector2 targetPos = new Vector2(targetX, 0f);
                if (animate) TweenHelper.MoveAnchored(this, beads[i], targetPos, 0.22f);
                else beads[i].anchoredPosition = targetPos;
            }
        }

        private void CheckOnePushAnswer()
        {
            if (_isTransitioning) return;
            int total = _topLeftCount + _bottomLeftCount;
            EvaluateAnswer(total == _currentProblem.TargetAnswer);
        }

        private void PopulateCoverEstimateButtons()
        {
            if (coverEstimateButtonRow == null) return;
            foreach (Transform child in coverEstimateButtonRow) Destroy(child.gameObject);

            int ans = _currentProblem.TargetAnswer;
            var options = new HashSet<int> { ans };
            int guard = 0;
            while (options.Count < 4 && guard < 40)
            {
                guard++;
                int candidate = Mathf.Clamp(ans + Random.Range(-3, 4), 1, 20);
                options.Add(candidate);
            }

            foreach (int val in options)
            {
                var go = new GameObject($"Opt_{val}", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(coverEstimateButtonRow, false);
                go.GetComponent<RectTransform>().sizeDelta = new Vector2(110f, 84f);
                go.GetComponent<Image>().color = new Color(0.914f, 0.871f, 0.788f, 1f);

                var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.transform.SetParent(go.transform, false);
                var tmp = txtGo.GetComponent<TextMeshProUGUI>();
                tmp.text = val.ToString();
                tmp.fontSize = 36;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.184f, 0.165f, 0.149f, 1f);
                var trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;

                int captured = val;
                go.GetComponent<Button>().onClick.AddListener(() => EvaluateAnswer(captured == _currentProblem.TargetAnswer));
            }
        }

        private void EvaluateAnswer(bool isCorrect)
        {
            if (_isTransitioning) return;
            var profile = ProfileManager.Instance.ActiveProfile;
            var res = ProfileManager.Instance.Adaptive.RecordAttempt(profile, _currentProblem, isCorrect);
            ProfileManager.Instance.Save();

            if (res.IsCorrect)
            {
                _isTransitioning = true;
                AudioHelper.Instance?.PlaySuccessChime();
                profile.RecordStrategyUsage(StrategyType.OnePush);
                SessionTimer.Instance?.NotifyTaskCompleted();
                mascotGuide?.Say(res.GentleFeedback, MascotPose.ProudHoldingCherry);
                Invoke(nameof(LoadNextProblem), 1.1f);
            }
            else if (workedExample != null)
            {
                workedExample.Play(_currentProblem, mascotGuide, () =>
                {
                    mascotGuide?.Say("Şimdi tekrar deneyebilirsin!", MascotPose.HappyWaving);
                });
            }
        }

        private void RequestVisualHelp()
        {
            var profile = ProfileManager.Instance.ActiveProfile;
            var newScaffold = ProfileManager.Instance.Adaptive.RequestMoreVisualSupport(profile, TopicArea.RekenrekBranch);
            ProfileManager.Instance.Save();
            UpdateScaffoldVisuals(newScaffold);
            mascotGuide?.Say("Görsel desteği açtım, rahatça bakabilirsin!", MascotPose.HappyWaving);
        }

        private void UpdateScaffoldVisuals(ScaffoldLevel scaffold)
        {
            if (currentCountHintText != null)
            {
                Color c = currentCountHintText.color;
                c.a = AdaptiveEngine.GetVisualHintAlpha(scaffold);
                currentCountHintText.color = c;
            }
        }
    }
}
