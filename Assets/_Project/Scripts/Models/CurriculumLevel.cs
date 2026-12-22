using System;

namespace KirazBahcesi.Models
{
    /// <summary>
    /// MEB Türkiye Yüzyılı Maarif Modeli (TYMM 2024-2026) sınıf kademeleri.
    /// </summary>
    [Serializable]
    public enum CurriculumLevel
    {
        Grade1_TYMM = 1, // MAT.1.1.1, MAT.1.1.7, MAT.1.2.1-1.2.4 (20'ye kadar eldesiz, 5'li şipşak, denge)
        Grade2_TYMM = 2, // MAT.2.2.1-2.2.3 (100'e kadar eldeli/onluk bozmalı, sayı doğrusu, yüzlük tablo)
        Grade3_TYMM = 3  // MAT.3.2.1-3.2.2 (1000'e kadar işlemler, boş sayı doğrusu, çözümleme, tahmin)
    }

    /// <summary>
    /// Siegler'in Örtüşen Dalgalar Modeli'ne göre görsel destek soldurma basamakları.
    /// Çocuk zorlandığında cezalandırılmadan alt basamağa (daha fazla görsel desteğe) dönebilir.
    /// </summary>
    [Serializable]
    public enum ScaffoldLevel
    {
        FullConcrete = 0,       // 01. Tam somut görsel destek (tüm meyveler/parmak eşleme görünür)
        StructuredFiveTen = 1,  // 02. 5'li / 10'lu yapı vurgulu (kavramsal subitising)
        DerivedSplit = 2,       // 03. Türetilmiş gerçekler / yarı soluk parçalama ipucu (Make-10)
        AbstractMental = 3      // 04. Doğrudan zihinsel çağırma (görsel destek soluk/gizli, istendiğinde açılır)
    }

    /// <summary>
    /// Uygulamadaki 5 eğitsel oyun sahnesine karşılık gelen konu alanları.
    /// </summary>
    [Serializable]
    public enum TopicArea
    {
        RekenrekBranch = 0, // Tek İtiş Meyve Dalı
        TenFrameCrate = 1,  // Gizli Ahşap Kasa (Subitising)
        SakuranboTree = 2,  // Kiraz Bölme Ağacı (Make-10, Genpo, Gen-genpo)
        GardenScale = 3,    // Bahçe Terazisi & Number Strings
        GardenPath = 4      // Bahçe Patikası & 100'lük Çiçek Tarlası
    }

    public static class CurriculumLevelExtensions
    {
        public static string ToTurkishLabel(this CurriculumLevel level)
        {
            switch (level)
            {
                case CurriculumLevel.Grade1_TYMM: return "1. Sınıf (MEB TYMM · 0–20)";
                case CurriculumLevel.Grade2_TYMM: return "2. Sınıf (MEB TYMM · 0–100)";
                case CurriculumLevel.Grade3_TYMM: return "3. Sınıf (MEB TYMM · 0–1000)";
                default: return "1. Sınıf";
            }
        }

        public static string ToTurkishLabel(this TopicArea topic)
        {
            switch (topic)
            {
                case TopicArea.RekenrekBranch: return "Tek İtiş Meyve Dalı";
                case TopicArea.TenFrameCrate: return "Gizli Ahşap Kasa";
                case TopicArea.SakuranboTree: return "Kiraz Bölme Ağacı";
                case TopicArea.GardenScale: return "Bahçe Terazisi";
                case TopicArea.GardenPath: return "Bahçe Patikası";
                default: return topic.ToString();
            }
        }
    }
}
