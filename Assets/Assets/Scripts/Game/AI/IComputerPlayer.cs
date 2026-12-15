using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>Bilgisayar rakibi: sırası geldiğinde GameDirector'ın Do* eylemlerini çağırır.</summary>
    public interface IComputerPlayer
    {
        PlayerState Player { get; }
        void Tick(float deltaTime);
    }

    public static class ComputerPlayerFactory
    {
        /// <summary>Henüz bilgisayar rakibi yok: null döner ve oyun hotseat olarak oynanır.</summary>
        public static IComputerPlayer Create(GameDirector director, PlayerState player) => null;
    }
}
