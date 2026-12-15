namespace ZarDuello.Game
{
    public enum GameMode
    {
        Hotseat,    // aynı bilgisayarda 2 kişi
        VsComputer  // bilgisayar rakibe karşı
    }

    /// <summary>Ana menüden oyun sahnesine taşınan seçimler.</summary>
    public static class GameSession
    {
        public static GameMode Mode = GameMode.Hotseat;
        public static string Player1Name = "Oyuncu 1";
        public static string Player2Name = "Oyuncu 2";

        public const string MenuScene = "AnaMenu";
        public const string GameScene = "Oyun";
    }
}
