using System;
using System.Collections.Generic;

namespace KirazBahcesi.Models
{
    [Serializable]
    public enum ProblemKind
    {
        RekenrekShowNumber,      // Hedef sayıyı tek itişte göster (örn. 7 veya 13)
        RekenrekCoverEstimate,   // Yaprak örtüsü altındaki kalanı tahmin et
        TenFrameSubitise,        // 2x5 kasada kaç meyve vardı?
        TenFrameMakeTen,         // 10'a kaç kaldı? (Boş gözlerde '?')
        SakuranboAddMake10,      // 8 + 5 -> 5'i 2 ve 3'e böl -> 10 + 3 = 13
        SakuranboSubGenpo,       // Büyük çıkanda Genpo: 13 - 9 -> (10 - 9) + 3 = 4
        SakuranboSubGenGenpo,    // Küçük çıkanda Gen-genpo: 12 - 3 -> (12 - 2) - 1 = 9
        ScaleBalanceRightMissing,// 10 = 7 + ?
        ScaleBalanceBothSides,   // 6 + 2 = ? + 5
        NumberStringStep,        // 3 soruluk Number String adımı (8+2 -> 8+2+4 -> 8+6)
        GardenPathJump           // Kurbağa +10 / +1 (veya +100) zıplama
    }

    [Serializable]
    public class MathProblem
    {
        public string Id;
        public TopicArea Topic;
        public ProblemKind Kind;
        public CurriculumLevel Level;

        public int OperandA;
        public int OperandB;
        public int OperandC;         // İki kefeli terazi (A + B = ? + C) veya Number String 3. terim
        public int TargetAnswer;
        public bool IsSubtraction;

        // Sakuranbo bölme yardımcıları
        public int SplitPartToTen;   // Örn. 8 + 5 için 2 (10'a tamamlayan parça)
        public int SplitRemainder;   // Örn. 8 + 5 için 3 (kalan parça)

        // Gösterim ve yönerge (1. sınıf için kısa, okuma yükü düşük)
        public string DisplayExpression;
        public string ShortPrompt;
        public StrategyType RecommendedStrategy;
        public string WorkedExampleHint;
    }

    /// <summary>
    /// MEB TYMM 1-3. sınıf ve 6 uluslararası müfredat stratejisine uygun problem üretici.
    /// </summary>
    public static class ProblemGenerator
    {
        public static MathProblem GenerateRekenrek(CurriculumLevel level, ScaffoldLevel scaffold, Random rng = null)
        {
            rng ??= new Random();
            bool useCover = scaffold >= ScaffoldLevel.DerivedSplit;

            int target;
            if (level == CurriculumLevel.Grade1_TYMM && scaffold == ScaffoldLevel.FullConcrete)
            {
                // Subitising + 5'li yapı: 3..10 arası
                target = rng.Next(3, 11);
            }
            else
            {
                // 6..19 arası 5'li ve 10'lu yapı (6-9 veya 11-19)
                target = rng.Next(6, 20);
            }

            if (useCover)
            {
                int total = target <= 10 ? 10 : 20;
                int visible = rng.Next(2, Math.Min(total - 1, 12));
                int hidden = total - visible;
                return new MathProblem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Topic = TopicArea.RekenrekBranch,
                    Kind = ProblemKind.RekenrekCoverEstimate,
                    Level = level,
                    OperandA = total,
                    OperandB = visible,
                    TargetAnswer = hidden,
                    DisplayExpression = $"{visible} + ? = {total}",
                    ShortPrompt = "Yaprak altında kaç meyve var?",
                    RecommendedStrategy = StrategyType.OnePush,
                    WorkedExampleHint = $"Toplam {total} meyve var. {visible} tanesi açıkta, demek ki örtüde {hidden} tane kaldı."
                };
            }

            string groupHint = target <= 5
                ? $"{target} meyveyi tek itişte kaydır!"
                : (target <= 10
                    ? $"Üst dalda 5 kırmızı + {target - 5} yeşil = {target}."
                    : $"Üst dalın tamamı 10, alt dalda {target - 10} meyve = {target}.");

            return new MathProblem
            {
                Id = Guid.NewGuid().ToString("N"),
                Topic = TopicArea.RekenrekBranch,
                Kind = ProblemKind.RekenrekShowNumber,
                Level = level,
                OperandA = target,
                TargetAnswer = target,
                DisplayExpression = target.ToString(),
                ShortPrompt = $"{target} meyveyi tek itişte sola kaydır!",
                RecommendedStrategy = StrategyType.OnePush,
                WorkedExampleHint = groupHint
            };
        }

        public static MathProblem GenerateTenFrame(CurriculumLevel level, ScaffoldLevel scaffold, bool askMakeTen, Random rng = null)
        {
            rng ??= new Random();
            int count = scaffold == ScaffoldLevel.FullConcrete
                ? rng.Next(1, 6)  // 5'e kadar algısal subitising (MAT.1.1.1)
                : rng.Next(4, 10); // 6-9 kavramsal subitising (5 + kalan)

            if (askMakeTen)
            {
                int missing = 10 - count;
                return new MathProblem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Topic = TopicArea.TenFrameCrate,
                    Kind = ProblemKind.TenFrameMakeTen,
                    Level = level,
                    OperandA = count,
                    TargetAnswer = missing,
                    DisplayExpression = $"{count} + ? = 10",
                    ShortPrompt = "10'a kaç kaldı?",
                    RecommendedStrategy = StrategyType.Make10,
                    WorkedExampleHint = $"Kasada {count} meyve var. Boş {missing} göz dolunca 10 olur."
                };
            }

            string hint = count <= 5
                ? $"Üst sırada {count} meyve var."
                : $"Üst sıra tam 5, alt sırada {count - 5} meyve: 5 + {count - 5} = {count}.";

            return new MathProblem
            {
                Id = Guid.NewGuid().ToString("N"),
                Topic = TopicArea.TenFrameCrate,
                Kind = ProblemKind.TenFrameSubitise,
                Level = level,
                OperandA = count,
                TargetAnswer = count,
                DisplayExpression = "?",
                ShortPrompt = "Kasada kaç meyve vardı?",
                RecommendedStrategy = StrategyType.ConceptualSubitising,
                WorkedExampleHint = hint
            };
        }

        /// <summary>
        /// Japonya Sakuranbo (Make-10 toplama, büyük çıkanda Genpo, küçük çıkanda Gen-genpo).
        /// </summary>
        public static MathProblem GenerateSakuranbo(CurriculumLevel level, bool subtraction, bool? forceGenpo = null, Random rng = null)
        {
            rng ??= new Random();

            if (!subtraction)
            {
                // 10'u geçen toplama: a in [6..9], b in [11-a .. 9] -> toplam 11..18
                int a = rng.Next(6, 10);
                int minB = 11 - a;
                int b = rng.Next(minB, 10);
                int toTen = 10 - a;
                int rem = b - toTen;

                return new MathProblem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Topic = TopicArea.SakuranboTree,
                    Kind = ProblemKind.SakuranboAddMake10,
                    Level = level,
                    OperandA = a,
                    OperandB = b,
                    TargetAnswer = a + b,
                    IsSubtraction = false,
                    SplitPartToTen = toTen,
                    SplitRemainder = rem,
                    DisplayExpression = $"{a} + {b} = ?",
                    ShortPrompt = $"{b} kirazını böl, {a}'i 10 yap!",
                    RecommendedStrategy = StrategyType.Make10,
                    WorkedExampleHint = $"{b}'i {toTen} ve {rem} diye bölelim. {a} + {toTen} = 10, 10 + {rem} = {a + b}."
                };
            }

            // Çıkarma: Genpo (büyük çıkan >= 6, örn. 13 - 9 -> 10 - 9 + 3) vs Gen-genpo (küçük çıkan <= 5, örn. 12 - 3 -> 12 - 2 - 1)
            bool useGenpo = forceGenpo ?? (rng.Next(0, 2) == 0);
            if (useGenpo)
            {
                int sub = rng.Next(6, 10); // 6..9 (büyük çıkan)
                int ones = rng.Next(1, sub); // 1..(sub-1) -> onluk bozma garanti
                int minuend = 10 + ones;
                int fromTen = 10 - sub;
                return new MathProblem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Topic = TopicArea.SakuranboTree,
                    Kind = ProblemKind.SakuranboSubGenpo,
                    Level = level,
                    OperandA = minuend,
                    OperandB = sub,
                    TargetAnswer = minuend - sub,
                    IsSubtraction = true,
                    SplitPartToTen = 10,
                    SplitRemainder = ones,
                    DisplayExpression = $"{minuend} − {sub} = ?",
                    ShortPrompt = $"Genpo: Önce 10'dan {sub} çıkar, sonra {ones} ekle!",
                    RecommendedStrategy = StrategyType.Genpo,
                    WorkedExampleHint = $"{minuend}'ü 10 ve {ones} diye ayıralım. 10 − {sub} = {fromTen}, {fromTen} + {ones} = {minuend - sub}."
                };
            }
            else
            {
                int sub = rng.Next(2, 6); // 2..5 (küçük çıkan)
                int ones = rng.Next(1, sub); // 1..(sub-1) -> 10'a inerek çıkarma
                int minuend = 10 + ones;
                int remSub = sub - ones;
                return new MathProblem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Topic = TopicArea.SakuranboTree,
                    Kind = ProblemKind.SakuranboSubGenGenpo,
                    Level = level,
                    OperandA = minuend,
                    OperandB = sub,
                    TargetAnswer = minuend - sub,
                    IsSubtraction = true,
                    SplitPartToTen = ones,
                    SplitRemainder = remSub,
                    DisplayExpression = $"{minuend} − {sub} = ?",
                    ShortPrompt = $"Gen-genpo: Önce {ones} çıkarıp 10'a in, sonra {remSub} çıkar!",
                    RecommendedStrategy = StrategyType.GenGenpo,
                    WorkedExampleHint = $"{sub}'i {ones} ve {remSub} diye bölelim. {minuend} − {ones} = 10, 10 − {remSub} = {minuend - sub}."
                };
            }
        }

        /// <summary>
        /// Bahçe Terazisi: Eşit işaretinin denge anlamı (10 = 7 + ?, 6 + 2 = ? + 5).
        /// </summary>
        public static MathProblem GenerateGardenScale(CurriculumLevel level, ScaffoldLevel scaffold, Random rng = null)
        {
            rng ??= new Random();
            bool bothSides = scaffold >= ScaffoldLevel.StructuredFiveTen || level >= CurriculumLevel.Grade2_TYMM;

            if (!bothSides)
            {
                int total = level == CurriculumLevel.Grade1_TYMM ? rng.Next(6, 15) : rng.Next(10, 21);
                int known = rng.Next(2, total - 1);
                int missing = total - known;
                return new MathProblem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Topic = TopicArea.GardenScale,
                    Kind = ProblemKind.ScaleBalanceRightMissing,
                    Level = level,
                    OperandA = total,
                    OperandB = known,
                    TargetAnswer = missing,
                    DisplayExpression = $"{total} = {known} + ?",
                    ShortPrompt = "Teraziyi dengele!",
                    RecommendedStrategy = total == 10 ? StrategyType.Make10 : StrategyType.CountOn,
                    WorkedExampleHint = $"Sol kefe {total}. Sağ kefede {known} var, {missing} ekleyince iki kefe dengelenir."
                };
            }

            int a = rng.Next(3, 9);
            int b = rng.Next(2, 8);
            int sum = a + b;
            int c = rng.Next(2, sum - 1);
            if (c == a || c == b) c = Math.Max(1, c - 1);
            int missingBoth = sum - c;

            return new MathProblem
            {
                Id = Guid.NewGuid().ToString("N"),
                Topic = TopicArea.GardenScale,
                Kind = ProblemKind.ScaleBalanceBothSides,
                Level = level,
                OperandA = a,
                OperandB = b,
                OperandC = c,
                TargetAnswer = missingBoth,
                DisplayExpression = $"{a} + {b} = ? + {c}",
                ShortPrompt = "İki kefeyi eşitle!",
                RecommendedStrategy = StrategyType.Make10,
                WorkedExampleHint = $"Sol kefe {a} + {b} = {sum}. Sağ kefede {c} var, {missingBoth} + {c} = {sum} olur."
            };
        }

        /// <summary>
        /// ABD (CCSS-M / NCTM / IES WWC) Number Strings: 3 soruluk bağlantılı mini set (örn. 8+2 -> 8+2+4 -> 8+6).
        /// </summary>
        public static List<MathProblem> GenerateNumberStringSet(CurriculumLevel level, Random rng = null)
        {
            rng ??= new Random();
            int baseA = rng.Next(6, 10);       // örn. 8
            int toTen = 10 - baseA;            // örn. 2
            int extra = rng.Next(2, 6);        // örn. 4
            int combinedB = toTen + extra;     // örn. 6

            return new List<MathProblem>
            {
                new MathProblem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Topic = TopicArea.GardenScale,
                    Kind = ProblemKind.NumberStringStep,
                    Level = level,
                    OperandA = baseA,
                    OperandB = toTen,
                    TargetAnswer = 10,
                    DisplayExpression = $"{baseA} + {toTen} = ?",
                    ShortPrompt = "Sayı Dizisi 1/3 — Önce 10'u bul!",
                    RecommendedStrategy = StrategyType.Make10,
                    WorkedExampleHint = $"{baseA} ile {toTen} birleşince tam 10 olur."
                },
                new MathProblem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Topic = TopicArea.GardenScale,
                    Kind = ProblemKind.NumberStringStep,
                    Level = level,
                    OperandA = baseA,
                    OperandB = toTen,
                    OperandC = extra,
                    TargetAnswer = 10 + extra,
                    DisplayExpression = $"{baseA} + {toTen} + {extra} = ?",
                    ShortPrompt = "Sayı Dizisi 2/3 — 10'un üstüne ekle!",
                    RecommendedStrategy = StrategyType.Make10,
                    WorkedExampleHint = $"{baseA} + {toTen} = 10 olduğunu biliyorsun. 10 + {extra} = {10 + extra}."
                },
                new MathProblem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Topic = TopicArea.GardenScale,
                    Kind = ProblemKind.NumberStringStep,
                    Level = level,
                    OperandA = baseA,
                    OperandB = combinedB,
                    TargetAnswer = baseA + combinedB,
                    DisplayExpression = $"{baseA} + {combinedB} = ?",
                    ShortPrompt = "Sayı Dizisi 3/3 — Şimdi bağlantı kur!",
                    RecommendedStrategy = StrategyType.Make10,
                    WorkedExampleHint = $"{combinedB} = {toTen} + {extra}. Önceki adımdaki gibi 10 + {extra} = {baseA + combinedB}."
                }
            };
        }

        /// <summary>
        /// Bahçe Patikası (2-3. sınıf): Kurbağa +10 / +1 (3. sınıfta +100) yay zıplamaları.
        /// </summary>
        public static MathProblem GenerateGardenPath(CurriculumLevel level, Random rng = null)
        {
            rng ??= new Random();
            int start;
            int jump;
            if (level == CurriculumLevel.Grade1_TYMM)
            {
                start = rng.Next(4, 12);
                jump = rng.Next(3, 9);
            }
            else if (level == CurriculumLevel.Grade2_TYMM)
            {
                start = rng.Next(12, 65);
                jump = rng.Next(11, 34); // En az bir +10 zıplaması gerektirir, toplam <= 99
            }
            else
            {
                // 3. Sınıf: 1000'e kadar boş sayı doğrusu
                start = rng.Next(120, 650);
                jump = rng.Next(110, 265);
            }

            int tens = (jump % 100) / 10;
            int ones = jump % 10;
            int hundreds = jump / 100;
            string hint = hundreds > 0
                ? $"{start}'den {hundreds} kez +100, {tens} kez +10, {ones} kez +1 zıpla: {start + jump}."
                : $"{start}'den {tens} kez +10, {ones} kez +1 zıpla: {start + jump}.";

            return new MathProblem
            {
                Id = Guid.NewGuid().ToString("N"),
                Topic = TopicArea.GardenPath,
                Kind = ProblemKind.GardenPathJump,
                Level = level,
                OperandA = start,
                OperandB = jump,
                TargetAnswer = start + jump,
                DisplayExpression = $"{start} + {jump} = ?",
                ShortPrompt = "Kurbağayı +10 ve +1 taşlarıyla zıplat!",
                RecommendedStrategy = StrategyType.EmptyNumberLine,
                WorkedExampleHint = hint
            };
        }
    }
}
