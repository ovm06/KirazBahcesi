using System;
using KirazBahcesi.Models;
using UnityEngine;

namespace KirazBahcesi.Core
{
    /// <summary>
    /// Çocuklara asla geri sayım veya hız baskısı göstermez.
    /// Arka planda günlük oyun süresini ve tamamlanan görev sayısını izler;
    /// 10-15 dk veya 10 görev sonunda akşam ışığında nazik kapanış ekranını tetikler.
    /// </summary>
    public class SessionTimer : MonoBehaviour
    {
        public const int GentleTaskThreshold = 10;

        public static SessionTimer Instance { get; private set; }

        public event Action OnGentleWindDownReached;
        public bool PendingWindDown { get; private set; }

        private bool _windDownTriggeredThisSession;
        private float _saveAccumulator;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            if (ProfileManager.Instance == null || ProfileManager.Instance.ActiveProfile == null)
                return;

            var profile = ProfileManager.Instance.ActiveProfile;
            profile.TodayPlayedSeconds += Time.unscaledDeltaTime;

            _saveAccumulator += Time.unscaledDeltaTime;
            if (_saveAccumulator >= 30f)
            {
                _saveAccumulator = 0f;
                ProfileManager.Instance.Save();
            }

            CheckGentleWindDown(profile);
        }

        public void NotifyTaskCompleted()
        {
            if (ProfileManager.Instance == null || ProfileManager.Instance.ActiveProfile == null)
                return;

            CheckGentleWindDown(ProfileManager.Instance.ActiveProfile);
        }

        public void DismissWindDownForToday()
        {
            _windDownTriggeredThisSession = true;
            PendingWindDown = false;
        }

        private void CheckGentleWindDown(ChildProfile profile)
        {
            if (_windDownTriggeredThisSession) return;

            bool timeReached = false;
            if (profile.DailyLimit != DailyLimitOption.Unlimited)
            {
                float limitSeconds = (int)profile.DailyLimit * 60f;
                timeReached = profile.TodayPlayedSeconds >= limitSeconds;
            }

            bool tasksReached = profile.TodayTasksCompleted >= GentleTaskThreshold;

            if (timeReached || tasksReached)
            {
                _windDownTriggeredThisSession = true;
                PendingWindDown = true;
                OnGentleWindDownReached?.Invoke();
            }
        }
    }
}
