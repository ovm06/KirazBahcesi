using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KirazBahcesi.Core
{
    /// <summary>
    /// Harici bağımlılık olmadan 60 FPS akıcı yaylanma (spring/ease) animasyonları sağlayan
    /// hafif C# Coroutine tween yardımcısı.
    /// </summary>
    public static class TweenHelper
    {
        public static float EaseOutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }

        public static float EaseOutBack(float t, float overshoot = 1.70158f)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + t * t * ((overshoot + 1f) * t + overshoot);
        }

        public static float EaseInOutSine(float t)
        {
            return -(Mathf.Cos(Mathf.PI * Mathf.Clamp01(t)) - 1f) * 0.5f;
        }

        public static Coroutine MoveAnchored(MonoBehaviour host, RectTransform target, Vector2 endPos, float duration, Action onComplete = null)
        {
            return host.StartCoroutine(MoveAnchoredRoutine(target, endPos, duration, onComplete));
        }

        private static IEnumerator MoveAnchoredRoutine(RectTransform target, Vector2 endPos, float duration, Action onComplete)
        {
            if (target == null) yield break;
            Vector2 start = target.anchoredPosition;
            float elapsed = 0f;
            duration = Mathf.Max(0.01f, duration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = EaseOutCubic(elapsed / duration);
                if (target != null) target.anchoredPosition = Vector2.LerpUnclamped(start, endPos, t);
                yield return null;
            }

            if (target != null) target.anchoredPosition = endPos;
            onComplete?.Invoke();
        }

        public static Coroutine JumpArcAnchored(MonoBehaviour host, RectTransform target, Vector2 endPos, float arcHeight, float duration, Action onComplete = null)
        {
            return host.StartCoroutine(JumpArcRoutine(target, endPos, arcHeight, duration, onComplete));
        }

        private static IEnumerator JumpArcRoutine(RectTransform target, Vector2 endPos, float arcHeight, float duration, Action onComplete)
        {
            if (target == null) yield break;
            Vector2 start = target.anchoredPosition;
            float elapsed = 0f;
            duration = Mathf.Max(0.01f, duration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float p = Mathf.Clamp01(elapsed / duration);
                Vector2 pos = Vector2.Lerp(start, endPos, EaseInOutSine(p));
                pos.y += Mathf.Sin(p * Mathf.PI) * arcHeight;
                if (target != null) target.anchoredPosition = pos;
                yield return null;
            }

            if (target != null) target.anchoredPosition = endPos;
            onComplete?.Invoke();
        }

        public static Coroutine PunchScale(MonoBehaviour host, Transform target, float punch = 0.16f, float duration = 0.28f)
        {
            return host.StartCoroutine(PunchScaleRoutine(target, punch, duration));
        }

        private static IEnumerator PunchScaleRoutine(Transform target, float punch, float duration)
        {
            if (target == null) yield break;
            Vector3 baseScale = target.localScale;
            float elapsed = 0f;
            duration = Mathf.Max(0.01f, duration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float p = Mathf.Clamp01(elapsed / duration);
                float bump = Mathf.Sin(p * Mathf.PI) * punch;
                if (target != null) target.localScale = baseScale * (1f + bump);
                yield return null;
            }

            if (target != null) target.localScale = baseScale;
        }

        public static Coroutine RotateZ(MonoBehaviour host, RectTransform target, float targetAngleZ, float duration)
        {
            return host.StartCoroutine(RotateZRoutine(target, targetAngleZ, duration));
        }

        private static IEnumerator RotateZRoutine(RectTransform target, float targetAngleZ, float duration)
        {
            if (target == null) yield break;
            float startZ = target.localEulerAngles.z;
            if (startZ > 180f) startZ -= 360f;
            float elapsed = 0f;
            duration = Mathf.Max(0.01f, duration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = EaseOutBack(elapsed / duration, 1.1f);
                float z = Mathf.LerpUnclamped(startZ, targetAngleZ, t);
                if (target != null) target.localEulerAngles = new Vector3(0f, 0f, z);
                yield return null;
            }

            if (target != null) target.localEulerAngles = new Vector3(0f, 0f, targetAngleZ);
        }

        public static Coroutine FadeCanvasGroup(MonoBehaviour host, CanvasGroup group, float endAlpha, float duration, Action onComplete = null)
        {
            return host.StartCoroutine(FadeRoutine(group, endAlpha, duration, onComplete));
        }

        private static IEnumerator FadeRoutine(CanvasGroup group, float endAlpha, float duration, Action onComplete)
        {
            if (group == null) yield break;
            float start = group.alpha;
            float elapsed = 0f;
            duration = Mathf.Max(0.01f, duration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                group.alpha = Mathf.Lerp(start, endAlpha, EaseOutCubic(elapsed / duration));
                yield return null;
            }

            group.alpha = endAlpha;
            onComplete?.Invoke();
        }

        public static Coroutine ScalePopIn(MonoBehaviour host, Transform target, float duration = 0.3f)
        {
            return host.StartCoroutine(ScalePopInRoutine(target, duration));
        }

        private static IEnumerator ScalePopInRoutine(Transform target, float duration)
        {
            if (target == null) yield break;
            float elapsed = 0f;
            duration = Mathf.Max(0.01f, duration);
            target.localScale = Vector3.zero;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float s = EaseOutBack(elapsed / duration);
                if (target != null) target.localScale = Vector3.one * s;
                yield return null;
            }

            if (target != null) target.localScale = Vector3.one;
        }
    }
}
