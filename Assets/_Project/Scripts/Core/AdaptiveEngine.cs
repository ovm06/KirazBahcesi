using System;
using KirazBahcesi.Models;

namespace KirazBahcesi.Core
{
    public struct AnswerEvaluationResult
    {
        public bool IsCorrect;
        public bool ScaffoldFadedUp;       // 2 doğru sonrası görsel ipucu bir kademe soldu
        public bool ShouldPlayWorkedExample; // Hata durumunda kirpi maskot çözümlü örneği gösterir
        public bool AllowCalmRetry;        // Cezalandırmadan tekrar deneme
        public ScaffoldLevel NewScaffold;
        public string GentleFeedback;
    }

    /// <summary>
    /// Siegler'in Örtüşen Dalgalar Modeli ve anti-kaygı ilkelerine dayalı adaptif soldurma motoru.
    /// - Art arda 2 doğru -> görsel ipucu bir kademe solar ve soyut sayıya yaklaşılır.
    /// - Hata durumunda kırmızı çarpı veya sert ses yok; çözümlü görsel örnek (worked example) gösterilir ve tekrar denetilir.
    /// - Çocuk zorlandığında cezalandırılmadan alt basamağa (daha fazla görsel desteğe) dönebilir.
    /// - 2. sınıf+ profilde 0-10'da sürekli en temel görsel desteğe ihtiyaç varsa tanı koymayan nazik öğretmen paylaşım notu üretir.
    /// </summary>
    public class AdaptiveEngine
    {
        public const int ConsecutiveCorrectToFade = 2;
        public const int BasicSupportNoteThreshold = 6;

        public AnswerEvaluationResult RecordAttempt(
            ChildProfile profile,
            MathProblem problem,
            bool isCorrect)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (problem == null) throw new ArgumentNullException(nameof(problem));

            var mastery = profile.GetOrCreateMastery(problem.Topic);
            mastery.TotalAttempts++;

            var result = new AnswerEvaluationResult
            {
                IsCorrect = isCorrect,
                NewScaffold = mastery.CurrentScaffold
            };

            // 2. sınıf ve üzeri için 0-10 aralığında en temel görsel destek ihtiyacını sessizce kaydet
            bool isBasicRange = problem.TargetAnswer <= 10 && problem.OperandA <= 10;
            if (profile.GradeLevel >= CurriculumLevel.Grade2_TYMM &&
                isBasicRange &&
                mastery.CurrentScaffold == ScaffoldLevel.FullConcrete)
            {
                mastery.Level0BasicSupportCount++;
            }

            if (isCorrect)
            {
                mastery.TotalCorrect++;
                mastery.ConsecutiveCorrect++;
                profile.TodayTasksCompleted++;
                profile.GardenFlowersBloomed++;

                if (mastery.ConsecutiveCorrect >= ConsecutiveCorrectToFade &&
                    mastery.CurrentScaffold < ScaffoldLevel.AbstractMental)
                {
                    mastery.CurrentScaffold = (ScaffoldLevel)((int)mastery.CurrentScaffold + 1);
                    mastery.ConsecutiveCorrect = 0;
                    result.ScaffoldFadedUp = true;
                    result.NewScaffold = mastery.CurrentScaffold;
                    result.GentleFeedback = "Harika! Şimdi biraz daha az ipucuyla deneyelim.";
                }
                else
                {
                    result.GentleFeedback = "Çok güzel! Bahçede yeni bir çiçek açtı.";
                }
            }
            else
            {
                // Cezalandırma yok; seri sıfırlanır ama çocuk puan/can kaybetmez.
                mastery.ConsecutiveCorrect = 0;
                result.ShouldPlayWorkedExample = true;
                result.AllowCalmRetry = true;
                result.GentleFeedback = "Birlikte bakalım! Şimdi tekrar deneyebilirsin.";
            }

            return result;
        }

        /// <summary>
        /// Çocuk kendi isteğiyle (cezalandırılmadan) bir alt görsel destek basamağına dönebilir.
        /// </summary>
        public ScaffoldLevel RequestMoreVisualSupport(ChildProfile profile, TopicArea topic)
        {
            if (profile == null) return ScaffoldLevel.FullConcrete;
            var mastery = profile.GetOrCreateMastery(topic);
            if (mastery.CurrentScaffold > ScaffoldLevel.FullConcrete)
            {
                mastery.CurrentScaffold = (ScaffoldLevel)((int)mastery.CurrentScaffold - 1);
            }
            mastery.ConsecutiveCorrect = 0;
            return mastery.CurrentScaffold;
        }

        /// <summary>
        /// Görsel ipucu saydamlığını (alpha) mevcut soldurma kademesine göre döndürür.
        /// </summary>
        public static float GetVisualHintAlpha(ScaffoldLevel scaffold)
        {
            switch (scaffold)
            {
                case ScaffoldLevel.FullConcrete: return 1.0f;
                case ScaffoldLevel.StructuredFiveTen: return 0.85f;
                case ScaffoldLevel.DerivedSplit: return 0.55f;
                case ScaffoldLevel.AbstractMental: return 0.18f;
                default: return 1.0f;
            }
        }

        /// <summary>
        /// 2. sınıf ve üzeri profilde 0-10 aralığında sürekli en temel görsel desteğe ihtiyaç duyuluyorsa
        /// ebeveyn paneli için tanı koymayan nazik öğretmen paylaşım notu üretir.
        /// </summary>
        public bool ShouldShowGentleTeacherNote(ChildProfile profile, out string noteText)
        {
            noteText = string.Empty;
            if (profile == null || profile.GradeLevel < CurriculumLevel.Grade2_TYMM)
                return false;

            int basicCount = 0;
            for (int i = 0; i < profile.TopicMasteries.Count; i++)
            {
                basicCount += profile.TopicMasteries[i].Level0BasicSupportCount;
            }

            if (basicCount >= BasicSupportNoteThreshold)
            {
                noteText =
                    "Bilgilendirme Notu: Çocuğunuz 0–10 arası işlemlerde somut görsel destekle kendini daha rahat hissediyor. " +
                    "Bu bir tanı değildir; ancak sınıf öğretmeniyle 5'li ve 10'lu görsel gruplama etkinliklerini paylaşmak " +
                    "zihinsel geçişi destekleyebilir.";
                return true;
            }

            return false;
        }
    }
}
