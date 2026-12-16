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
        public static IComputerPlayer Create(GameDirector director, PlayerState player) => new SimpleComputerPlayer(director, player);
    }

    /// <summary>
    /// AiBrain kararlarını, insanların gördüğü hızda ve fiziksel zarlarla uygulayan basit rakip.
    /// </summary>
    public sealed class SimpleComputerPlayer : IComputerPlayer
    {
        private const float ThinkDelay = 0.75f;

        public PlayerState Player { get; }
        private readonly GameDirector _director;
        private float _wait = ThinkDelay;

        public SimpleComputerPlayer(GameDirector director, PlayerState player)
        {
            _director = director;
            Player = player;
        }

        public void Tick(float dt)
        {
            _wait -= dt;
            if (_wait > 0) return;
            _wait = ThinkDelay;

            var m = _director.Match;
            var a = AiBrain.Decide(m);
            bool ok;
            switch (a.Type)
            {
                case AiBrain.ActionType.PlayCard: ok = _director.DoPlayCard(Player.Index, a.Index, a.Target); break;
                case AiBrain.ActionType.Sacrifice: ok = _director.DoSacrifice(Player.Index, a.Index); break;
                case AiBrain.ActionType.GoToBattle: ok = _director.DoGoToBattle(); break;
                case AiBrain.ActionType.Roll: ok = _director.DoRoll(); break;
                case AiBrain.ActionType.SetHolds:
                    ok = true;
                    for (int i = 0; i < a.Holds.Length; i++)
                        if (m.Dice.IsHeld(i) != a.Holds[i]) _director.DoToggleHold(i);
                    _wait = ThinkDelay * 0.6f;
                    break;
                case AiBrain.ActionType.GoToAttack: ok = _director.DoGoToAttack(); break;
                case AiBrain.ActionType.SelectAbility: ok = _director.DoSelectAbility(a.Index, a.Options); break;
                case AiBrain.ActionType.UseProtection: ok = _director.DoUseProtection(); break;
                case AiBrain.ActionType.SkipAttack: ok = _director.DoSkipAttack(); break;
                case AiBrain.ActionType.DefenseRoll: ok = _director.DoDefenseRoll(); break;
                case AiBrain.ActionType.Pass: ok = _director.DoPass(); break;
                case AiBrain.ActionType.EndTurn: ok = _director.DoEndTurn(AiBrain.ChooseEndDiscards(m, Player)); break;
                default: ok = false; break;
            }
            // Tepki penceresinde bir eylem uygulanamazsa pas geçilir: bilgisayar soruyu cevapsız bırakmaz.
            if (!ok && m.InResponse) ok = _director.DoPass();
            if (!ok) UnityEngine.Debug.LogWarning($"[ZarDuello] Bilgisayar eylemi uygulanamadı: {a} ({m.Phase})");
        }
    }
}
