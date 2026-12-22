using System;

namespace KirazBahcesi.Models
{
    /// <summary>
    /// Çocukların kullandığı zihinsel toplama/çıkarma stratejileri.
    /// Siegler'in Örtüşen Dalgalar Modeli ve uluslararası müfredat stratejileriyle uyumludur.
    /// </summary>
    [Serializable]
    public enum StrategyType
    {
        Make10 = 0,               // 10 Yaptım (Singapur Make-10 / Japonya Sakuranbo)
        Doubles = 1,              // İki Kat / İkiz Sayılar (Avustralya Doubles / Near Doubles)
        CountOn = 2,              // Üzerine Saydım (MEB büyük sayıdan üzerine sayma)
        Retrieval = 3,            // Aklımdan Bildim (Doğrudan bellekten çağırma)
        ConceptualSubitising = 4, // 5'li/10'lu yapıyı anında görme
        OnePush = 5,              // Rekenrek tek itiş
        Genpo = 6,                // Japonya Genpo: 13 - 9 -> (10 - 9) + 3
        GenGenpo = 7,             // Japonya Gen-genpo: 12 - 3 -> (12 - 2) - 1
        EmptyNumberLine = 8       // Boş sayı doğrusu (+10 / +1 zıplamaları)
    }

    public static class StrategyTypeExtensions
    {
        public static string ToTurkishLabel(this StrategyType strategy)
        {
            switch (strategy)
            {
                case StrategyType.Make10: return "10 Yaptım";
                case StrategyType.Doubles: return "İki Kat";
                case StrategyType.CountOn: return "Üzerine Saydım";
                case StrategyType.Retrieval: return "Aklımdan Bildim";
                case StrategyType.ConceptualSubitising: return "5'li/10'lu Gördüm";
                case StrategyType.OnePush: return "Tek İtişle Yaptım";
                case StrategyType.Genpo: return "10'dan Çıkardım";
                case StrategyType.GenGenpo: return "10'a İnerek Çıkardım";
                case StrategyType.EmptyNumberLine: return "Onluk Zıpladım";
                default: return "Diğer";
            }
        }
    }
}
