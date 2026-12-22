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
    /// Scene_GardenPath — Bahçe Patikası (Boş Sayı Doğrusu) ve 100'lük Çiçek Tarlası (2-3. Sınıf).
    /// Kurbağa karakter +10 / +1 (3. sınıfta +100) yay zıplamalarıyla hedef sayıya ulaşır.
    /// </summary>
    public class GardenPathController : MonoBehaviour
    {
        [Header("Patika ve Kurbağa")]
        [SerializeField] private RectTransform frogRect;
        [SerializeField] private RectTransform pathStartAnchor;
        [SerializeField] private RectTransform pathEndAnchor;
        [SerializeField] private TextMeshProUGUI expressionText;
        [SerializeField] private TextMeshProUGUI currentPositionText;
        [SerializeField] private TextMeshProUGUI jumpLogText;

        [Header("Zıplama Butonları")]
        [SerializeField] private Button btnJumpPlus100;
        [SerializeField] private Button btnJumpPlus10;
        [SerializeField] private Button btnJumpPlus1;
        [SerializeField] private Button btnResetPath;
        [SerializeField] private Button btnCheck;
        [SerializeField] private Button btnToggleHundredChart;
        [SerializeField] private Button btnBackMenu;

        [Header("100'lük Çiçek Tarlası")]
        [SerializeField] private GameObject hundredChartPanel;
        [SerializeField] private Transform hundredChartGrid;

        [Header("Maskot ve Çözümlü Örnek")]
        [SerializeField] private MascotGuide mascotGuide;
        [SerializeField] private WorkedExamplePlayer workedExample;

        private MathProblem _currentProblem;
        private int _currentValue;
        private bool _isTransitioning;
        private readonly List<string> _jumpSteps = new List<string>();
        private readonly List<Image> _hundredCells = new List<Image>();

        private void Start()
        {
            EnsureManagers();
            if (btnJumpPlus100 != null) btnJumpPlus100.onClick.AddListener(() => PerformHop(100));
            if (btnJumpPlus10 != null) btnJumpPlus10.onClick.AddListener(() => PerformHop(10));
            if (btnJumpPlus1 != null) btnJumpPlus1.onClick.AddListener(() => PerformHop(1));
            if (btnResetPath != null) btnResetPath.onClick.AddListener(ResetCurrentAttempt);
            if (btnCheck != null) btnCheck.onClick.AddListener(CheckPathAnswer);
            if (btnToggleHundredChart != null) btnToggleHundredChart.onClick.AddListener(ToggleHundredChart);
            if (btnBackMenu != null) btnBackMenu.onClick.AddListener(() => SceneManager.LoadScene("Scene_MainMenu"));

            BuildHundredChart();
            if (hundredChartPanel != null) hundredChartPanel.SetActive(false);

            LoadNextProblem();
        }

        private void EnsureManagers()
        {
            if (ProfileManager.Instance == null) new GameObject("ProfileManager").AddComponent<ProfileManager>();
            if (AudioHelper.Instance == null) new GameObject("AudioHelper").AddComponent<AudioHelper>();
            if (SessionTimer.Instance == null) new GameObject("SessionTimer").AddComponent<SessionTimer>();
        }

        private void BuildHundredChart()
        {
            if (hundredChartGrid == null) return;
            foreach (Transform c in hundredChartGrid) Destroy(c.gameObject);
            _hundredCells.Clear();

            for (int n = 1; n <= 100; n++)
            {
                var cell = new GameObject($"Cell_{n}", typeof(RectTransform), typeof(Image));
                cell.transform.SetParent(hundredChartGrid, false);
                var img = cell.GetComponent<Image>();
                img.color = new Color(0.984f, 0.973f, 0.945f, 1f);
                _hundredCells.Add(img);

                var txtGo = new GameObject("N", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.transform.SetParent(cell.transform, false);
                var trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;

                var tmp = txtGo.GetComponent<TextMeshProUGUI>();
                tmp.text = n.ToString();
                tmp.fontSize = 18;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.184f, 0.165f, 0.149f, 1f);
            }
        }

        public void LoadNextProblem()
        {
            _isTransitioning = false;
            var profile = ProfileManager.Instance.ActiveProfile;
            _currentProblem = ProblemGenerator.GenerateGardenPath(profile.GradeLevel);

            if (btnJumpPlus100 != null)
                btnJumpPlus100.gameObject.SetActive(profile.GradeLevel >= CurriculumLevel.Grade3_TYMM);

            if (expressionText != null) expressionText.text = _currentProblem.DisplayExpression;
            ResetCurrentAttempt();
            mascotGuide?.Say(_currentProblem.ShortPrompt, MascotPose.HappyWaving, "path_prompt");
        }

        private void ResetCurrentAttempt()
        {
            if (_isTransitioning) return;
            _currentValue = _currentProblem.OperandA;
            _jumpSteps.Clear();
            _jumpSteps.Add(_currentValue.ToString());
            UpdateFrogAndLog(false);
        }

        private void PerformHop(int amount)
        {
            if (_isTransitioning) return;
            int maxAllowed = _currentProblem.TargetAnswer + 40;
            if (_currentValue + amount > maxAllowed) return;

            _currentValue += amount;
            _jumpSteps.Add($"+{amount} → {_currentValue}");
            AudioHelper.Instance?.PlayHop();
            UpdateFrogAndLog(true);
        }

        private void UpdateFrogAndLog(bool animateArc)
        {
            if (currentPositionText != null) currentPositionText.text = $"Konum: {_currentValue}";
            if (jumpLogText != null) jumpLogText.text = string.Join("  ", _jumpSteps);

            if (frogRect != null && pathStartAnchor != null && pathEndAnchor != null)
            {
                float progress = Mathf.Clamp01(
                    (float)(_currentValue - _currentProblem.OperandA) /
                    Mathf.Max(1, _currentProblem.OperandB));
                Vector2 targetPos = Vector2.Lerp(pathStartAnchor.anchoredPosition, pathEndAnchor.anchoredPosition, progress);

                if (animateArc)
                    TweenHelper.JumpArcAnchored(this, frogRect, targetPos, 95f, 0.35f);
                else
                    frogRect.anchoredPosition = targetPos;
            }

            HighlightHundredChart();
        }

        private void HighlightHundredChart()
        {
            if (_hundredCells.Count < 100) return;
            Color normal = new Color(0.984f, 0.973f, 0.945f, 1f);
            Color startCol = new Color(0.420f, 0.608f, 0.431f, 0.65f);
            Color curCol = ProfileManager.Instance.GetPrimaryFruitColor();

            int curMod = ((_currentValue - 1) % 100) + 1;
            int startMod = ((_currentProblem.OperandA - 1) % 100) + 1;

            for (int i = 0; i < 100; i++)
            {
                int val = i + 1;
                if (val == curMod) _hundredCells[i].color = curCol;
                else if (val == startMod) _hundredCells[i].color = startCol;
                else _hundredCells[i].color = normal;
            }
        }

        private void CheckPathAnswer()
        {
            if (_isTransitioning) return;
            var profile = ProfileManager.Instance.ActiveProfile;
            bool isCorrect = _currentValue == _currentProblem.TargetAnswer;
            var res = ProfileManager.Instance.Adaptive.RecordAttempt(profile, _currentProblem, isCorrect);
            ProfileManager.Instance.Save();

            if (res.IsCorrect)
            {
                _isTransitioning = true;
                AudioHelper.Instance?.PlaySuccessChime();
                profile.RecordStrategyUsage(StrategyType.EmptyNumberLine);
                SessionTimer.Instance?.NotifyTaskCompleted();
                mascotGuide?.Say($"Süper zıplama! {_currentProblem.TargetAnswer} taşına ulaştın.", MascotPose.ProudHoldingCherry);
                Invoke(nameof(LoadNextProblem), 1.2f);
            }
            else if (workedExample != null)
            {
                workedExample.Play(_currentProblem, mascotGuide, () =>
                {
                    ResetCurrentAttempt();
                    mascotGuide?.Say("Baştan +10 ve +1 zıplayarak deneyelim!", MascotPose.HappyWaving);
                });
            }
        }

        private void ToggleHundredChart()
        {
            if (hundredChartPanel != null)
            {
                hundredChartPanel.SetActive(!hundredChartPanel.activeSelf);
                HighlightHundredChart();
            }
        }
    }
}
