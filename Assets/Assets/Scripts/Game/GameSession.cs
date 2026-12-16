using ZarDuello.Core;

namespace ZarDuello.Game
{
    public enum GameMode
    {
        Hotseat,    // aynı bilgisayarda 2 kişi
        VsComputer  // bilgisayar rakibe karşı
    }

    /// <summary>Ana menüden (ve kahraman seçiminden) oyun sahnesine taşınan seçimler.</summary>
    public static class GameSession
    {
        public static GameMode Mode = GameMode.Hotseat;
        public static string Player1Name = "Oyuncu 1";
        public static string Player2Name = "Oyuncu 2";
        /// <summary>Seçilen kahramanlar. Seçim ekranı atlanırsa (ör. sahne doğrudan açılırsa) Sınır Bekçisi.</summary>
        public static HeroDef Player1Hero = HeroDatabase.SinirBekcisi;
        public static HeroDef Player2Hero = HeroDatabase.SinirBekcisi;

        public const string MenuScene = "AnaMenu";
        public const string GameScene = "Oyun";
    }
}
