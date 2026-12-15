using System;

namespace ZarDuello.Core
{
    /// <summary>Kart sistemi: deste, el, çekme, enerji için feda etme ve kart oynama.</summary>
    public partial class MatchController
    {
        public const int StartingHand = 4;
        public const int HandLimit = 7;
        public const int EnergyPerSacrifice = 1;

        public event Action<PlayerState, CardDef> CardPlayed;
        public event Action<PlayerState, CardDef> CardSacrificed;
        public event Action<PlayerState, CardDef> CardDrawn;

        partial void OnMatchStartPartial()
        {
            foreach (var p in Players)
            {
                p.Deck.Clear(); p.Hand.Clear(); p.Discard.Clear();
                if (DeckFactory != null) p.Deck.AddRange(DeckFactory(p));
                else p.Deck.AddRange(CardDatabase.StarterDeck());
                Shuffle(p);
                Draw(p, StartingHand, log: false);
            }
        }

        /// <summary>İsteğe bağlı: oyuncuya özel deste kurmak için.</summary>
        public Func<PlayerState, System.Collections.Generic.IEnumerable<CardDef>> DeckFactory { get; set; }

        partial void OnIncomePartial(PlayerState player)
        {
            Draw(player, 1);
        }

        partial void OnTurnEndPartial(PlayerState player)
        {
            // "Sonraki saldırı" bonusları ve ek atış hakları bir sonraki tura taşınır.
        }

        private void Shuffle(PlayerState p)
        {
            for (int i = p.Deck.Count - 1; i > 0; i--)
            {
                int j = Rng.Range(0, i + 1);
                (p.Deck[i], p.Deck[j]) = (p.Deck[j], p.Deck[i]);
            }
        }

        public void Draw(PlayerState p, int count, bool log = true)
        {
            for (int n = 0; n < count; n++)
            {
                if (p.Deck.Count == 0)
                {
                    if (p.Discard.Count == 0) return;
                    p.Deck.AddRange(p.Discard);
                    p.Discard.Clear();
                    Shuffle(p);
                    if (log) Log($"{p.Name} atılan kartları karıştırıp desteye geri koydu.");
                }
                var card = p.Deck[p.Deck.Count - 1];
                p.Deck.RemoveAt(p.Deck.Count - 1);
                if (p.Hand.Count >= HandLimit)
                {
                    p.Discard.Add(card);
                    if (log) Log($"{p.Name} elinde yer yok: {card.Name} atıldı.");
                    continue;
                }
                p.Hand.Add(card);
                CardDrawn?.Invoke(p, card);
                if (log) Log($"{p.Name} kart çekti.");
            }
            p.Notify();
        }

        private CardTiming CurrentTimingFor(PlayerState p)
        {
            if (Phase == Phase.GameOver || Phase == Phase.NotStarted) return CardTiming.None;
            if (Phase == Phase.Defense) return p == Opponent ? CardTiming.Defense : CardTiming.None;
            if (p != Active) return CardTiming.None;
            switch (Phase)
            {
                case Phase.Main1:
                case Phase.Main2: return CardTiming.Main;
                case Phase.Roll: return CardTiming.Roll;
                default: return CardTiming.None;
            }
        }

        /// <summary>Oyuncu şu an kart feda edebilir mi (kendi kararı olan bir aşamada mı)?</summary>
        public bool CanSacrifice(PlayerState p) => CurrentTimingFor(p) != CardTiming.None;

        /// <summary>Kart şu an oynanabilir mi? reason: neden oynanamadığı.</summary>
        public bool CanPlay(PlayerState p, CardDef card, out string reason)
        {
            var timing = CurrentTimingFor(p);
            if (timing == CardTiming.None) { reason = "Şu an kart oynayamazsın."; return false; }
            if ((card.Timing & timing) == 0) { reason = "Bu kart bu aşamada oynanamaz."; return false; }
            if (p.Energy < card.Cost) { reason = $"Yetersiz enerji ({p.Energy}/{card.Cost})."; return false; }
            foreach (var e in card.Effects)
            {
                if (e.Kind == CardEffectKind.ExtraRoll && Phase == Phase.Roll && Dice.AllHeld)
                { reason = "Tüm zarlar tutulu."; return false; }
                if (e.Kind == CardEffectKind.PreventDamage && Pending == null)
                { reason = "Engellenecek saldırı yok."; return false; }
            }
            reason = null;
            return true;
        }

        public bool CanPlay(PlayerState p, CardDef card) => CanPlay(p, card, out _);

        public bool PlayCard(PlayerState p, int handIndex)
        {
            if (handIndex < 0 || handIndex >= p.Hand.Count) return false;
            var card = p.Hand[handIndex];
            if (!CanPlay(p, card, out var reason)) { Log(reason); return false; }

            p.SpendEnergy(card.Cost);
            p.Hand.RemoveAt(handIndex);
            p.Discard.Add(card);
            Log($"{p.Name} oynadı: {card.Name}");
            CardPlayed?.Invoke(p, card);

            var foe = Players[1 - p.Index];
            foreach (var e in card.Effects) ApplyEffect(p, foe, e);
            p.Notify();
            AfterDirectEffect();
            return true;
        }

        public bool SacrificeCard(PlayerState p, int handIndex)
        {
            if (handIndex < 0 || handIndex >= p.Hand.Count) return false;
            if (!CanSacrifice(p)) return false;
            var card = p.Hand[handIndex];
            p.Hand.RemoveAt(handIndex);
            p.Discard.Add(card);
            p.GainEnergy(EnergyPerSacrifice);
            Log($"{p.Name} {card.Name} kartını feda etti (+{EnergyPerSacrifice} enerji).");
            CardSacrificed?.Invoke(p, card);
            return true;
        }

        private void ApplyEffect(PlayerState self, PlayerState foe, CardEffect e)
        {
            switch (e.Kind)
            {
                case CardEffectKind.NextAttackBonus:
                    self.NextAttackBonus += e.Amount;
                    break;
                case CardEffectKind.DirectDamage:
                    int dealt = foe.TakeDamage(e.Amount);
                    Log($"{foe.Name} {dealt} hasar aldı.");
                    RaiseDamaged(foe, dealt);
                    break;
                case CardEffectKind.Poison:
                    foe.AddStatus(StatusType.Zehir, e.Amount);
                    break;
                case CardEffectKind.Stun:
                    foe.AddStatus(StatusType.Sersemletme, e.Amount);
                    break;
                case CardEffectKind.Shield:
                    self.AddStatus(StatusType.Kalkan, e.Amount);
                    break;
                case CardEffectKind.Heal:
                    RaiseHealed(self, self.Heal(e.Amount));
                    break;
                case CardEffectKind.Cleanse:
                    self.ClearStatus(StatusType.Zehir);
                    self.ClearStatus(StatusType.Sersemletme);
                    break;
                case CardEffectKind.Draw:
                    Draw(self, e.Amount);
                    break;
                case CardEffectKind.ExtraRoll:
                    if (Phase == Phase.Roll) Dice.AddRolls(e.Amount);
                    else self.BonusRollsThisTurn += e.Amount;
                    break;
                case CardEffectKind.PreventDamage:
                    if (Pending != null) Pending.ExtraBlock += e.Amount;
                    break;
                case CardEffectKind.PermanentDamage:
                    self.PermanentDamageBonus += e.Amount;
                    break;
                case CardEffectKind.PermanentBlock:
                    self.PermanentBlockBonus += e.Amount;
                    break;
            }
        }
    }
}
