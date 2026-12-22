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
    /// Scene_SakuranboTree — Japonya MEXT Kiraz Bölme Ağacı.
    /// - Toplama (Make-10): 8 + 5 işleminde 5 kirazına dokununca iki dal açılıp 2 ve 3'e bölünür;
    ///   2'yi 8'in sepetine taşıyınca 10'luk kasa dolar ve 10 + 3 = 13 olur.
    /// - Çıkarma: Büyük çıkanda Genpo (13 - 9 -> 10 - 9 + 3) ve küçük çıkanda Gen-genpo (12 - 3 -> 12 - 2 - 1)
    ///   ayrı modlarla öğretilir.
    /// </summary>
    public class SakuranboController : MonoBehaviour
    {
        public enum SakuranboMode
        {
            AdditionMake10 = 0,
            SubtractionGenpo = 1,
            SubtractionGenGenpo = 2
        }

        [Header("İfade ve Adımlar")]
        [SerializeField] private TextMeshProUGUI expressionText;
        [SerializeField] private TextMeshProUGUI modeBadgeText;
        [SerializeField] private TextMeshProUGUI tenBasketText;
        [SerializeField] private TextMeshProUGUI stepEquationText;

        [Header("Etkileşimli Kiraz Dalları")]
        [SerializeField] private Button btnSplitCherry;
        [SerializeField] private TextMeshProUGUI splitCherryLabel;
        [SerializeField] private GameObject splitBranchesRoot;
        [SerializeField] private Button btnLeftPartToTen;
        [SerializeField] private TextMeshProUGUI leftPartLabel;
        [SerializeField] private RectTransform leftPartRect;
        [SerializeField] private RectTransform tenBasketRect;
        [SerializeField] private TextMeshProUGUI rightRemainderLabel;

        [Header("Cevap ve Mod Seçimi")]
        [SerializeField] private Transform answerChoicesParent;
        [SerializeField] private Button btnSwitchMode;
        [SerializeField] private Button btnBackMenu;
        [SerializeField] private MascotGuide mascotGuide;
        [SerializeField] private WorkedExamplePlayer workedExample;

        private SakuranboMode _mode = SakuranboMode.AdditionMake10;
        private MathProblem _currentProblem;
        private bool _isSplit;
        private bool _isMergedToTen;
        private bool _isTransitioning;
        private Vector2 _leftPartOriginalPos;

        private void Start()
        {
            EnsureManagers();
            if (leftPartRect != null) _leftPartOriginalPos = leftPartRect.anchoredPosition;

            if (btnSplitCherry != null) btnSplitCherry.onClick.AddListener(OnSplitCherryClicked);
            if (btnLeftPartToTen != null) btnLeftPartToTen.onClick.AddListener(OnMovePartToTenClicked);
            if (btnSwitchMode != null) btnSwitchMode.onClick.AddListener(CycleMode);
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
            StopAllCoroutines();
            _isTransitioning = false;
            var profile = ProfileManager.Instance.ActiveProfile;
            bool isSub = _mode != SakuranboMode.AdditionMake10;
            bool? forceGenpo = _mode == SakuranboMode.SubtractionGenpo ? true :
                               (_mode == SakuranboMode.SubtractionGenGenpo ? false : (bool?)null);

            _currentProblem = ProblemGenerator.GenerateSakuranbo(profile.GradeLevel, isSub, forceGenpo);
            _isSplit = false;
            _isMergedToTen = false;

            if (expressionText != null) expressionText.text = _currentProblem.DisplayExpression;
            if (modeBadgeText != null) modeBadgeText.text = GetModeTitle(_mode);
            if (tenBasketText != null) tenBasketText.text = isSub ? $"{_currentProblem.OperandA}" : $"{_currentProblem.OperandA} sepeti";
            if (splitCherryLabel != null) splitCherryLabel.text = isSub && _mode == SakuranboMode.SubtractionGenpo
                ? $"{_currentProblem.OperandA}\n(Böl)"
                : $"{_currentProblem.OperandB}\n(Böl)";
            if (stepEquationText != null) stepEquationText.text = "1. Adım: Kiraza dokun ve iki dala böl!";

            if (splitBranchesRoot != null) splitBranchesRoot.SetActive(false);
            if (leftPartRect != null) leftPartRect.anchoredPosition = _leftPartOriginalPos;
            if (answerChoicesParent != null) answerChoicesParent.gameObject.SetActive(false);

            mascotGuide?.Say(_currentProblem.ShortPrompt, MascotPose.GentlyPointingLeft, "sakuranbo_prompt");
        }

        private void OnSplitCherryClicked()
        {
            if (_isSplit || _isTransitioning) return;
            _isSplit = true;
            AudioHelper.Instance?.PlayWoodTap();

            if (splitBranchesRoot != null)
            {
                splitBranchesRoot.SetActive(true);
                TweenHelper.ScalePopIn(this, splitBranchesRoot.transform, 0.3f);
            }

            if (leftPartLabel != null) leftPartLabel.text = _currentProblem.SplitPartToTen.ToString();
            if (rightRemainderLabel != null) rightRemainderLabel.text = _currentProblem.SplitRemainder.ToString();

            if (_mode == SakuranboMode.AdditionMake10)
            {
                if (stepEquationText != null)
                    stepEquationText.text = $"2. Adım: {_currentProblem.SplitPartToTen} kirazını {_currentProblem.OperandA} sepetine gönder!";
            }
            else if (_mode == SakuranboMode.SubtractionGenpo)
            {
                if (stepEquationText != null)
                    stepEquationText.text = $"2. Adım: 10'dan {_currentProblem.OperandB} çıkar, sonra {_currentProblem.SplitRemainder} ekle!";
            }
            else
            {
                if (stepEquationText != null)
                    stepEquationText.text = $"2. Adım: {_currentProblem.OperandA}'den önce {_currentProblem.SplitPartToTen} çıkarıp 10 yap!";
            }
        }

        private void OnMovePartToTenClicked()
        {
            if (!_isSplit || _isMergedToTen || _isTransitioning) return;
            _isMergedToTen = true;
            AudioHelper.Instance?.PlaySuccessChime();

            if (leftPartRect != null && tenBasketRect != null)
            {
                TweenHelper.MoveAnchored(this, leftPartRect, tenBasketRect.anchoredPosition, 0.35f, () =>
                {
                    TweenHelper.PunchScale(this, tenBasketRect, 0.18f, 0.3f);
                });
            }

            if (_mode == SakuranboMode.AdditionMake10)
            {
                if (tenBasketText != null) tenBasketText.text = "10 Kasa Doldu!";
                if (stepEquationText != null) stepEquationText.text = $"10 + {_currentProblem.SplitRemainder} = ?";
            }
            else if (_mode == SakuranboMode.SubtractionGenpo)
            {
                int diff = 10 - _currentProblem.OperandB;
                if (tenBasketText != null) tenBasketText.text = $"10 − {_currentProblem.OperandB} = {diff}";
                if (stepEquationText != null) stepEquationText.text = $"{diff} + {_currentProblem.SplitRemainder} = ?";
            }
            else
            {
                if (tenBasketText != null) tenBasketText.text = "10'a İndik!";
                if (stepEquationText != null) stepEquationText.text = $"10 − {_currentProblem.SplitRemainder} = ?";
            }

            PopulateAnswerChoices();
        }

        private void PopulateAnswerChoices()
        {
            if (answerChoicesParent == null) return;
            answerChoicesParent.gameObject.SetActive(true);
            foreach (Transform c in answerChoicesParent) Destroy(c.gameObject);

            int ans = _currentProblem.TargetAnswer;
            var unique = new System.Collections.Generic.List<int> { ans };
            int[] candidateOffsets = { -2, -1, 1, 2, 3, -3 };
            for (int i = 0; i < candidateOffsets.Length && unique.Count < 4; i++)
            {
                int cand = ans + candidateOffsets[i];
                if (cand >= 1 && !unique.Contains(cand)) unique.Add(cand);
            }

            // Karıştır (doğru cevap hep aynı sırada çıkmasın)
            for (int i = unique.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int tmpVal = unique[i];
                unique[i] = unique[j];
                unique[j] = tmpVal;
            }

            for (int i = 0; i < unique.Count; i++)
            {
                int val = unique[i];
                var go = new GameObject($"Choice_{val}", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(answerChoicesParent, false);
                go.GetComponent<RectTransform>().sizeDelta = new Vector2(120f, 84f);
                go.GetComponent<Image>().color = new Color(0.984f, 0.973f, 0.945f, 1f);

                var txtGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.transform.SetParent(go.transform, false);
                var trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;

                var tmp = txtGo.GetComponent<TextMeshProUGUI>();
                tmp.text = val.ToString();
                tmp.fontSize = 36;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.184f, 0.165f, 0.149f, 1f);

                int captured = val;
                go.GetComponent<Button>().onClick.AddListener(() => SubmitAnswer(captured));
            }
        }

        private void SubmitAnswer(int val)
        {
            if (_isTransitioning) return;
            var profile = ProfileManager.Instance.ActiveProfile;
            bool isCorrect = val == _currentProblem.TargetAnswer;
            var res = ProfileManager.Instance.Adaptive.RecordAttempt(profile, _currentProblem, isCorrect);
            ProfileManager.Instance.Save();

            if (res.IsCorrect)
            {
                _isTransitioning = true;
                AudioHelper.Instance?.PlaySuccessChime();
                profile.RecordStrategyUsage(_currentProblem.RecommendedStrategy);
                SessionTimer.Instance?.NotifyTaskCompleted();
                mascotGuide?.Say($"Harika! {_currentProblem.DisplayExpression.Replace("?", val.ToString())}", MascotPose.ProudHoldingCherry);
                Invoke(nameof(LoadNextProblem), 1.2f);
            }
            else if (workedExample != null)
            {
                workedExample.Play(_currentProblem, mascotGuide, () =>
                {
                    mascotGuide?.Say("Şimdi doğru cevabı seçebilirsin!", MascotPose.HappyWaving);
                });
            }
        }

        private void CycleMode()
        {
            _mode = (SakuranboMode)(((int)_mode + 1) % 3);
            AudioHelper.Instance?.PlayWoodTap();
            LoadNextProblem();
        }

        private static string GetModeTitle(SakuranboMode mode)
        {
            switch (mode)
            {
                case SakuranboMode.AdditionMake10: return "Toplama · 10'a Tamamlama (Sakuranbo)";
                case SakuranboMode.SubtractionGenpo: return "Çıkarma · Büyük Çıkan (Genpo)";
                case SakuranboMode.SubtractionGenGenpo: return "Çıkarma · Küçük Çıkan (Gen-genpo)";
                default: return "Kiraz Bölme";
            }
        }
    }
}
