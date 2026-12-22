using KirazBahcesi.Core;
using KirazBahcesi.Models;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KirazBahcesi.UI
{
    public enum MascotPose
    {
        HappyWaving = 0,
        CuriousThinking = 1,
        GentlyPointingLeft = 2,
        ProudHoldingCherry = 3
    }

    /// <summary>
    /// Kirpi bahçıvan maskotu. Asla kızgın/üzgün ifade göstermez.
    /// 1. sınıf için okuma yükünü azaltan çok kısa Türkçe cümleler ve yumuşak yaylanma animasyonu kullanır.
    /// </summary>
    public class MascotGuide : MonoBehaviour
    {
        [SerializeField] private RawImage mascotSheetImage;
        [SerializeField] private TextMeshProUGUI speechText;
        [SerializeField] private RectTransform bubbleRect;
        [SerializeField] private TMP_FontAsset standardFont;
        [SerializeField] private TMP_FontAsset dyslexiaFont;

        private void OnEnable()
        {
            if (ProfileManager.Instance != null)
            {
                ProfileManager.Instance.OnAccessibilityChanged += ApplyAccessibility;
                if (ProfileManager.Instance.ActiveProfile != null)
                    ApplyAccessibility(ProfileManager.Instance.ActiveProfile.Accessibility);
            }
        }

        private void OnDisable()
        {
            if (ProfileManager.Instance != null)
                ProfileManager.Instance.OnAccessibilityChanged -= ApplyAccessibility;
        }

        public void Configure(RawImage sheetImg, TextMeshProUGUI text, RectTransform bubble)
        {
            mascotSheetImage = sheetImg;
            speechText = text;
            bubbleRect = bubble;
            SetPose(MascotPose.HappyWaving);
        }

        public void Say(string shortTurkishMessage, MascotPose pose = MascotPose.HappyWaving, string voiceKey = null)
        {
            SetPose(pose);
            if (speechText != null) speechText.text = shortTurkishMessage;
            if (bubbleRect != null) TweenHelper.PunchScale(this, bubbleRect, 0.08f, 0.24f);
            if (mascotSheetImage != null) TweenHelper.PunchScale(this, mascotSheetImage.transform, 0.10f, 0.25f);
            if (!string.IsNullOrEmpty(voiceKey) && AudioHelper.Instance != null)
                AudioHelper.Instance.PlayVoicePrompt(voiceKey, shortTurkishMessage);
        }

        public void SetPose(MascotPose pose)
        {
            if (mascotSheetImage == null) return;
            // 2x2 sprite sheet UV Rect (sol-üst: 0, sağ-üst: 1, sol-alt: 2, sağ-alt: 3)
            switch (pose)
            {
                case MascotPose.HappyWaving:
                    mascotSheetImage.uvRect = new Rect(0f, 0.5f, 0.5f, 0.5f);
                    break;
                case MascotPose.CuriousThinking:
                    mascotSheetImage.uvRect = new Rect(0.5f, 0.5f, 0.5f, 0.5f);
                    break;
                case MascotPose.GentlyPointingLeft:
                    mascotSheetImage.uvRect = new Rect(0f, 0f, 0.5f, 0.5f);
                    break;
                case MascotPose.ProudHoldingCherry:
                    mascotSheetImage.uvRect = new Rect(0.5f, 0f, 0.5f, 0.5f);
                    break;
            }
        }

        private void ApplyAccessibility(AccessibilitySettings settings)
        {
            if (speechText == null || settings == null) return;
            if (settings.DyslexiaFriendlyFont)
            {
                if (dyslexiaFont != null) speechText.font = dyslexiaFont;
                speechText.characterSpacing = 3.5f;
                speechText.lineSpacing = 14f;
            }
            else
            {
                if (standardFont != null) speechText.font = standardFont;
                speechText.characterSpacing = 0f;
                speechText.lineSpacing = 4f;
            }
        }
    }
}
