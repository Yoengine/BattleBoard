using System;
using System.Collections.Generic;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>
    /// Hedef seçtiren bir kart için adım adım seçim: zar, yüz, ±1, örnek zar ya da
    /// oyuncu + durum efekti. Her adım HUD'daki seçim panelinde düğmelerle sorulur.
    /// </summary>
    public sealed class CardTargetFlow
    {
        private readonly GameDirector _director;
        private readonly HudView _hud;
        private readonly PlayerState _player;
        private readonly CardDef _card;
        private readonly CardEffect _effect;
        private readonly Action<CardTarget> _done;
        private readonly List<int> _dice = new List<int>();
        private readonly List<DiceFace> _faces = new List<DiceFace>();

        private MatchController Match => _director.Match;

        public CardTargetFlow(GameDirector director, HudView hud, PlayerState player, CardDef card, Action<CardTarget> done)
        {
            _director = director;
            _hud = hud;
            _player = player;
            _card = card;
            _effect = card.TargetEffect.Value;
            _done = done;
        }

        public void Start()
        {
            switch (_effect.Kind)
            {
                case CardEffectKind.SetDiceFace:
                case CardEffectKind.AdjustDie:
                case CardEffectKind.CopyDie:
                case CardEffectKind.ForceReroll:
                    AskDie();
                    break;
                default:
                    AskStatus();
                    break;
            }
        }

        private void Ask(string title, List<(string, Action)> options) =>
            _hud.ShowChoice($"{_card.Name}: {title}", options, _director.CancelChoice);

        // ------------------------------------------------------------- zarlar

        private string DieLabel(int i) => $"{i + 1}. zar: {DiceFaceInfo.Name(Match.TargetDice[i], Match.TargetDiceOwner.Hero.Dice)}";

        private void AskDie()
        {
            var set = Match.TargetDice;
            var options = new List<(string, Action)>();
            for (int i = 0; i < set.Count; i++)
            {
                if (_dice.Contains(i)) continue;
                // ±1: değeri sınırda olsa bile en az bir yöne gidebilir; geçersiz yön sonraki adımda elenir.
                int die = i;
                options.Add((DieLabel(i), () => OnDie(die)));
            }
            string title = _effect.Kind == CardEffectKind.CopyDie ? "değişecek zarı seç"
                : _effect.Kind == CardEffectKind.ForceReroll ? "yeniden atılacak zarı seç"
                : _effect.Kind == CardEffectKind.SetDiceFace && _effect.Amount > 1 ? $"{_dice.Count + 1}. zarı seç"
                : "zarı seç";
            Ask(title, options);
        }

        private void OnDie(int die)
        {
            _dice.Add(die);
            switch (_effect.Kind)
            {
                case CardEffectKind.SetDiceFace: AskFace(); break;
                case CardEffectKind.AdjustDie: AskDelta(die); break;
                case CardEffectKind.CopyDie: AskSource(die); break;
                default: Finish(new CardTarget { Dice = _dice.ToArray() }); break;
            }
        }

        private void AskFace()
        {
            var options = new List<(string, Action)>();
            for (int f = 1; f <= 6; f++)
            {
                var face = (DiceFace)f;
                options.Add((DiceFaceInfo.Name(face, Match.TargetDiceOwner.Hero.Dice), () => OnFace(face)));
            }
            Ask($"{_dice[_dice.Count - 1] + 1}. zar hangi yüze dönsün?", options);
        }

        private void OnFace(DiceFace face)
        {
            _faces.Add(face);
            int want = Math.Min(Math.Max(1, _effect.Amount), Match.TargetDice.Count);
            if (_dice.Count < want) AskDie();
            else Finish(new CardTarget { Dice = _dice.ToArray(), Faces = _faces.ToArray() });
        }

        private void AskDelta(int die)
        {
            int v = (int)Match.TargetDice[die];
            var options = new List<(string, Action)>();
            if (v > 1) options.Add(($"-1 → {DiceFaceInfo.Name((DiceFace)(v - 1), Match.TargetDiceOwner.Hero.Dice)}", () => Finish(new CardTarget { Dice = new[] { die }, Delta = -1 })));
            if (v < 6) options.Add(($"+1 → {DiceFaceInfo.Name((DiceFace)(v + 1), Match.TargetDiceOwner.Hero.Dice)}", () => Finish(new CardTarget { Dice = new[] { die }, Delta = 1 })));
            Ask($"{die + 1}. zar ({v}) ne olsun?", options);
        }

        private void AskSource(int die)
        {
            var set = Match.TargetDice;
            var options = new List<(string, Action)>();
            for (int i = 0; i < set.Count; i++)
            {
                if (i == die) continue;
                int src = i;
                options.Add((DieLabel(i), () => Finish(new CardTarget { Dice = new[] { die }, Source = src })));
            }
            Ask($"{die + 1}. zar hangi zarın aynısı olsun?", options);
        }

        // ------------------------------------------------------ durum efektleri

        private static readonly StatusType[] Statuses =
            { StatusType.Zehir, StatusType.Sersemletme, StatusType.Kalkan, StatusType.Koruma, StatusType.Ates, StatusType.BuyuCemberi };

        private void AskStatus()
        {
            var options = new List<(string, Action)>();
            // Koruyucu Muska: sana gelmek üzere olan efekti engelle.
            if (_effect.Kind == CardEffectKind.RemoveOrBlockStatus)
                foreach (var s in new[] { StatusType.Zehir, StatusType.Sersemletme })
                    if (Match.CanBlockIncoming(_player, s, out _))
                    {
                        var st = s;
                        options.Add(($"Gelen {MatchController.StatusName(s)}: engelle",
                            () => Finish(new CardTarget { Status = st, BlockIncoming = true })));
                    }
            foreach (var pl in Match.Players)
                foreach (var s in Statuses)
                {
                    int n = pl.Status(s);
                    if (n <= 0 || !MatchController.CanTargetStatus(_player, pl, s, _effect.Kind)) continue;
                    int who = pl.Index;
                    var st = s;
                    options.Add(($"{pl.Name}: {MatchController.StatusName(s)} ({n})",
                        () => Finish(new CardTarget { Player = who, Status = st })));
                }
            string title = _effect.Kind == CardEffectKind.TransferStatus ? "aktarılacak efekti seç" : "efekti seç";
            Ask(title, options);
        }

        private void Finish(CardTarget t) => _done(t);
    }
}
