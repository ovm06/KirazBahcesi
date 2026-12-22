using System;
using System.Collections;
using KirazBahcesi.Core;
using KirazBahcesi.Models;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KirazBahcesi.UI
{
    /// <summary>
    /// Hata durumunda kırmızı çarpı veya sert uyarı yerine kirpi maskot eşliğinde
    /// adım adım çözümlü görsel örnek (worked example) gösterir ve çocuğu sakin tekrar denemeye davet eder.
    /// </summary>
    public class WorkedExamplePlayer : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panelGroup;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI stepText;
        [SerializeField] private TextMeshProUGUI visualDiagramText;
        [SerializeField] private Button retryButton;

        private Action _onRetryRequested;
        private Coroutine _playRoutine;

        public void Configure(CanvasGroup group, TextMeshProUGUI title, TextMeshProUGUI step, TextMeshProUGUI diagram, Button retryBtn)
        {
            panelGroup = group;
            titleText = title;
            stepText = step;
            visualDiagramText = diagram;
            retryButton = retryBtn;

            if (retryButton != null)
            {
                retryButton.onClick.RemoveAllListeners();
                retryButton.onClick.AddListener(HandleRetryClicked);
            }

            HideImmediate();
        }

        public void Play(MathProblem problem, MascotGuide mascot, Action onRetry)
        {
            _onRetryRequested = onRetry;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            if (AudioHelper.Instance != null) AudioHelper.Instance.PlayGentleHint();
            if (mascot != null) mascot.Say("Birlikte bakalım!", MascotPose.CuriousThinking);

            if (_playRoutine != null) StopCoroutine(_playRoutine);
            _playRoutine = StartCoroutine(PlayStepsRoutine(problem));
        }

        private IEnumerator PlayStepsRoutine(MathProblem problem)
        {
            if (panelGroup != null)
            {
                panelGroup.alpha = 0f;
                panelGroup.blocksRaycasts = true;
                TweenHelper.FadeCanvasGroup(this, panelGroup, 1f, 0.25f);
            }

            if (titleText != null) titleText.text = "Birlikte Çözelim";
            if (retryButton != null) retryButton.interactable = false;

            if (stepText != null) stepText.text = problem.DisplayExpression;
            if (visualDiagramText != null) visualDiagramText.text = BuildVisualStep(problem, 0);
            yield return new WaitForSeconds(0.9f);

            if (stepText != null) stepText.text = problem.WorkedExampleHint;
            if (visualDiagramText != null)
            {
                visualDiagramText.text = BuildVisualStep(problem, 1);
                TweenHelper.PunchScale(this, visualDiagramText.transform, 0.10f, 0.3f);
            }
            yield return new WaitForSeconds(0.8f);

            if (retryButton != null)
            {
                retryButton.interactable = true;
                TweenHelper.PunchScale(this, retryButton.transform, 0.12f, 0.25f);
            }
        }

        private static string BuildVisualStep(MathProblem p, int phase)
        {
            switch (p.Kind)
            {
                case ProblemKind.SakuranboAddMake10:
                    return phase == 0
                        ? $"{p.OperandA} + {p.OperandB}\n      / \\\n     {p.SplitPartToTen}   {p.SplitRemainder}"
                        : $"({p.OperandA} + {p.SplitPartToTen}) + {p.SplitRemainder} = 10 + {p.SplitRemainder} = {p.TargetAnswer}";
                case ProblemKind.SakuranboSubGenpo:
                    return phase == 0
                        ? $"{p.OperandA} = 10 + {p.SplitRemainder}"
                        : $"(10 − {p.OperandB}) + {p.SplitRemainder} = {10 - p.OperandB} + {p.SplitRemainder} = {p.TargetAnswer}";
                case ProblemKind.SakuranboSubGenGenpo:
                    return phase == 0
                        ? $"{p.OperandB} = {p.SplitPartToTen} + {p.SplitRemainder}"
                        : $"({p.OperandA} − {p.SplitPartToTen}) − {p.SplitRemainder} = 10 − {p.SplitRemainder} = {p.TargetAnswer}";
                case ProblemKind.TenFrameSubitise:
                case ProblemKind.TenFrameMakeTen:
                    int top = Mathf.Min(5, p.OperandA);
                    int bot = Mathf.Max(0, p.OperandA - 5);
                    return $"Üst sıra: {new string('●', top)}{new string('○', 5 - top)}\nAlt sıra: {new string('●', bot)}{new string('○', 5 - bot)}";
                default:
                    return p.WorkedExampleHint;
            }
        }

        private void HandleRetryClicked()
        {
            if (AudioHelper.Instance != null) AudioHelper.Instance.PlayWoodTap();
            if (panelGroup != null)
            {
                TweenHelper.FadeCanvasGroup(this, panelGroup, 0f, 0.2f, () =>
                {
                    HideImmediate();
                    _onRetryRequested?.Invoke();
                });
            }
            else
            {
                HideImmediate();
                _onRetryRequested?.Invoke();
            }
        }

        public void HideImmediate()
        {
            if (panelGroup != null)
            {
                panelGroup.alpha = 0f;
                panelGroup.blocksRaycasts = false;
            }
            gameObject.SetActive(false);
        }
    }
}
