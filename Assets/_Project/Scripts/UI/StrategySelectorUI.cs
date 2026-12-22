using System;
using KirazBahcesi.Core;
using KirazBahcesi.Models;
using UnityEngine;
using UnityEngine.UI;

namespace KirazBahcesi.UI
{
    /// <summary>
    /// Doğru cevap sonrası tek dokunuşla "Nasıl çözdün?" seçimi:
    /// 10 Yaptım / İki Kat / Üzerine Saydım / Aklımdan Bildim.
    /// Seçilen strateji ebeveyn paneli grafiği için yerel profile kaydedilir.
    /// </summary>
    public class StrategySelectorUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Button btnMake10;
        [SerializeField] private Button btnDoubles;
        [SerializeField] private Button btnCountOn;
        [SerializeField] private Button btnRetrieval;

        private Action<StrategyType> _onSelected;

        public void Configure(CanvasGroup cg, Button make10, Button doubles, Button countOn, Button retrieval)
        {
            group = cg;
            btnMake10 = make10;
            btnDoubles = doubles;
            btnCountOn = countOn;
            btnRetrieval = retrieval;

            Bind(btnMake10, StrategyType.Make10);
            Bind(btnDoubles, StrategyType.Doubles);
            Bind(btnCountOn, StrategyType.CountOn);
            Bind(btnRetrieval, StrategyType.Retrieval);

            HideImmediate();
        }

        private void Bind(Button btn, StrategyType type)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => Select(type));
        }

        public void Show(Action<StrategyType> onSelected)
        {
            _onSelected = onSelected;
            gameObject.SetActive(true);
            if (group != null)
            {
                group.alpha = 0f;
                group.blocksRaycasts = true;
                TweenHelper.FadeCanvasGroup(this, group, 1f, 0.2f);
            }
            TweenHelper.ScalePopIn(this, transform, 0.25f);
        }

        private void Select(StrategyType strategy)
        {
            if (AudioHelper.Instance != null) AudioHelper.Instance.PlayWoodTap();

            if (ProfileManager.Instance != null && ProfileManager.Instance.ActiveProfile != null)
            {
                ProfileManager.Instance.ActiveProfile.RecordStrategyUsage(strategy);
                ProfileManager.Instance.Save();
            }

            HideImmediate();
            _onSelected?.Invoke(strategy);
        }

        public void HideImmediate()
        {
            if (group != null)
            {
                group.alpha = 0f;
                group.blocksRaycasts = false;
            }
            gameObject.SetActive(false);
        }
    }
}
