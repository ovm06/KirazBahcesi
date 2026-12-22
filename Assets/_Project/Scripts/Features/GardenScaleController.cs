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
    /// Scene_GardenScale — Bahçe Terazisi & Sayı Dizileri (Number Strings).
    /// - İki kefeli tahta terazide eşit işaretinin denge anlamı: 10 = 7 + ? ve 6 + 2 = ? + 5.
    /// - 3 soruluk ABD Number Strings mini setleri (örn. 8+2 -> 8+2+4 -> 8+6).
    /// - Doğru cevap sonrası tek dokunuşla "Nasıl çözdün?" (StrategySelectorUI) açılır.
    /// </summary>
    public class GardenScaleController : MonoBehaviour
    {
        [Header("Terazi Görselleri")]
        [SerializeField] private RectTransform scaleBeamRect;
        [SerializeField] private TextMeshProUGUI leftPanText;
        [SerializeField] private TextMeshProUGUI rightPanText;
        [SerializeField] private TextMeshProUGUI expressionText;
        [SerializeField] private TextMeshProUGUI modeLabel;

        [Header("Kontroller")]
        [SerializeField] private Button btnAddOne;
        [SerializeField] private Button btnRemoveOne;
        [SerializeField] private Button btnAddFive;
        [SerializeField] private Button btnCheckBalance;
        [SerializeField] private Button btnToggleNumberStrings;
        [SerializeField] private Button btnBackMenu;

        [Header("Maskot, Çözümlü Örnek ve Strateji Seçici")]
        [SerializeField] private MascotGuide mascotGuide;
        [SerializeField] private WorkedExamplePlayer workedExample;
        [SerializeField] private StrategySelectorUI strategySelector;

        private bool _numberStringMode;
        private List<MathProblem> _stringSet = new List<MathProblem>();
        private int _stringIndex;
        private MathProblem _currentProblem;
        private int _playerAddedValue;
        private bool _isTransitioning;

        private void Start()
        {
            EnsureManagers();
            if (btnAddOne != null) btnAddOne.onClick.AddListener(() => AdjustWeight(1));
            if (btnRemoveOne != null) btnRemoveOne.onClick.AddListener(() => AdjustWeight(-1));
            if (btnAddFive != null) btnAddFive.onClick.AddListener(() => AdjustWeight(5));
            if (btnCheckBalance != null) btnCheckBalance.onClick.AddListener(CheckBalance);
            if (btnToggleNumberStrings != null) btnToggleNumberStrings.onClick.AddListener(ToggleMode);
            if (btnBackMenu != null) btnBackMenu.onClick.AddListener(() => SceneManager.LoadScene("Scene_MainMenu"));

            LoadNextProblem();
        }

        private void EnsureManagers()
        {
            if (ProfileManager.Instance == null) new GameObject("ProfileManager").AddComponent<ProfileManager>();
            if (AudioHelper.Instance == null) new GameObject("AudioHelper").AddComponent<AudioHelper>();
            if (SessionTimer.Instance == null) new GameObject("SessionTimer").AddComponent<SessionTimer>();
        }

        public void LoadNextProblem()
        {
            _isTransitioning = false;
            var profile = ProfileManager.Instance.ActiveProfile;
            var mastery = profile.GetOrCreateMastery(TopicArea.GardenScale);

            if (_numberStringMode)
            {
                if (_stringSet == null || _stringSet.Count == 0 || _stringIndex >= _stringSet.Count)
                {
                    _stringSet = ProblemGenerator.GenerateNumberStringSet(profile.GradeLevel);
                    _stringIndex = 0;
                }
                _currentProblem = _stringSet[_stringIndex];
                if (modeLabel != null) modeLabel.text = $"Sayı Dizisi ({_stringIndex + 1}/3)";
            }
            else
            {
                _currentProblem = ProblemGenerator.GenerateGardenScale(profile.GradeLevel, mastery.CurrentScaffold);
                if (modeLabel != null) modeLabel.text = "Bahçe Terazisi · Denge";
            }

            _playerAddedValue = 0;
            if (expressionText != null) expressionText.text = _currentProblem.DisplayExpression;
            UpdateScaleVisuals();
            mascotGuide?.Say(_currentProblem.ShortPrompt, MascotPose.CuriousThinking, "scale_prompt");
        }

        private void AdjustWeight(int delta)
        {
            if (_isTransitioning) return;
            _playerAddedValue = Mathf.Clamp(_playerAddedValue + delta, 0, 30);
            AudioHelper.Instance?.PlayWoodTap();
            UpdateScaleVisuals();
        }

        private void UpdateScaleVisuals()
        {
            int leftWeight;
            int rightWeight;

            if (_currentProblem.Kind == ProblemKind.ScaleBalanceRightMissing)
            {
                leftWeight = _currentProblem.OperandA;
                rightWeight = _currentProblem.OperandB + _playerAddedValue;
                if (leftPanText != null) leftPanText.text = $"{_currentProblem.OperandA}";
                if (rightPanText != null) rightPanText.text = $"{_currentProblem.OperandB} + {_playerAddedValue}";
            }
            else if (_currentProblem.Kind == ProblemKind.ScaleBalanceBothSides)
            {
                leftWeight = _currentProblem.OperandA + _currentProblem.OperandB;
                rightWeight = _playerAddedValue + _currentProblem.OperandC;
                if (leftPanText != null) leftPanText.text = $"{_currentProblem.OperandA} + {_currentProblem.OperandB}";
                if (rightPanText != null) rightPanText.text = $"{_playerAddedValue} + {_currentProblem.OperandC}";
            }
            else
            {
                // Number String: sol kefe işlem, sağ kefe çocuğun koyduğu toplam
                leftWeight = _currentProblem.TargetAnswer;
                rightWeight = _playerAddedValue;
                if (leftPanText != null) leftPanText.text = _currentProblem.DisplayExpression.Replace(" = ?", "");
                if (rightPanText != null) rightPanText.text = $"{_playerAddedValue}";
            }

            float diff = leftWeight - rightWeight;
            float angle = Mathf.Clamp(diff * 2.5f, -18f, 18f);
            if (scaleBeamRect != null)
            {
                TweenHelper.RotateZ(this, scaleBeamRect, angle, 0.3f);
            }
        }

        private void CheckBalance()
        {
            if (_isTransitioning) return;
            var profile = ProfileManager.Instance.ActiveProfile;
            bool isCorrect = _playerAddedValue == _currentProblem.TargetAnswer;
            var res = ProfileManager.Instance.Adaptive.RecordAttempt(profile, _currentProblem, isCorrect);
            ProfileManager.Instance.Save();

            if (res.IsCorrect)
            {
                _isTransitioning = true;
                AudioHelper.Instance?.PlaySuccessChime();
                SessionTimer.Instance?.NotifyTaskCompleted();
                if (_numberStringMode) _stringIndex++;

                mascotGuide?.Say("Tam dengede! Nasıl çözdüğünü seçer misin?", MascotPose.ProudHoldingCherry);

                if (strategySelector != null)
                {
                    strategySelector.transform.SetAsLastSibling();
                    strategySelector.Show(_ => LoadNextProblem());
                }
                else
                {
                    Invoke(nameof(LoadNextProblem), 1.1f);
                }
            }
            else if (workedExample != null)
            {
                workedExample.Play(_currentProblem, mascotGuide, () =>
                {
                    mascotGuide?.Say("Şimdi kefeyi tekrar dengeleyelim!", MascotPose.HappyWaving);
                });
            }
        }

        private void ToggleMode()
        {
            _numberStringMode = !_numberStringMode;
            _stringIndex = 0;
            _stringSet.Clear();
            AudioHelper.Instance?.PlayWoodTap();
            LoadNextProblem();
        }
    }
}
