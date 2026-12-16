using System;

namespace ZarDuello.Core
{
    /// <summary>
    /// Kart sistemi: deste, el, çekme, feda ve kart oynama.
    /// Enerji kalıcı değildir: kart oynamak için o an kart feda edilir; kart oynandıktan sonra
    /// artan enerji yok olur. Aşama ya da söz değişince kullanılmayan enerji de yok olur.
    /// </summary>
    public partial class MatchController
    {
        public const int StartingHand = 4;

        public event Action<PlayerState, CardDef> CardPlayed;
        public event Action<PlayerState, CardDef> CardSacrificed;
        public event Action<PlayerState, CardDef> CardDrawn;

        partial void OnMatchStartPartial()
        {
            foreach (var p in Players)
            {
                p.Deck.Clear(); p.Hand.Clear(); p.Discard.Clear(); p.DiscardHidden.Clear();
                if (DeckFactory != null) p.Deck.AddRange(DeckFactory(p));
                else p.Deck.AddRange(CardDatabase.DeckFor(p.Hero));
                Shuffle(p);
                Draw(p, StartingHand, log: false);
            }
        }

        /// <summary>İsteğe bağlı: oyuncuya özel deste kurmak için.</summary>
        public Func<PlayerState, System.Collections.Generic.IEnumerable<CardDef>> DeckFactory { get; set; }

        /// <summary>
        /// Oyuncunun el limiti: kahramanın limiti (varsayılan 5), her Kervan +1, her 3 Kasırga -1 (en az 1).
        /// </summary>
        public static int HandLimitOf(PlayerState p)
        {
            int baseLimit = p.Hero != null ? p.Hero.HandLimit : HeroDef.DefaultHandLimit;
            int limit = baseLimit + p.Status(StatusType.Kervan) - p.Status(StatusType.Kasirga) / KasirgaPerHandLimit;
            return Math.Max(1, limit);
        }

        /// <summary>Income: el, limite ulaşana kadar doldurulur. El zaten limitte ya da üstündeyse kart çekilmez.</summary>
        partial void OnIncomePartial(PlayerState player)
        {
            int missing = HandLimitOf(player) - player.Hand.Count;
            if (missing <= 0)
            {
                Log($"{player.Name} eli dolu ({player.Hand.Count}), kart çekmedi.");
                return;
            }
            int before = player.Hand.Count;
            Draw(player, missing, log: false);
            Log($"{player.Name} {player.Hand.Count - before} kart çekti.");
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
                    p.DiscardHidden.Clear();
                    Shuffle(p);
                    if (log) Log($"{p.Name} atılan kartları karıştırıp desteye geri koydu.");
                }
                var card = p.Deck[p.Deck.Count - 1];
                p.Deck.RemoveAt(p.Deck.Count - 1);
                p.Hand.Add(card); // tur sonunda el limiti yok: kartlarla yapılan çekimler limiti aşabilir
                CardDrawn?.Invoke(p, card);
                if (log) Log($"{p.Name} kart çekti.");
            }
            p.Notify();
        }

        /// <summary>
        /// Oyuncu için şu anki zamanlama. Kendi turunda: Main 1 / Battle / Main 2.
        /// Tepki penceresinde yalnızca söz sahibi: aktifse "kendi turunda tepki",
        /// pasifse "rakibin turunda tepki". Diğer her durumda hiçbir kart oynanamaz.
        /// </summary>
        public CardTiming CurrentTimingFor(PlayerState p)
        {
            if (Window != null)
            {
                if (p.Index != Window.Holder) return CardTiming.None;
                return p == Active ? CardTiming.ResponseOwnTurn : CardTiming.ResponseFoeTurn;
            }
            if (p != Active) return CardTiming.None;
            switch (Phase)
            {
                case Phase.Main1: return CardTiming.Main1;
                case Phase.Main2: return CardTiming.Main2;
                case Phase.Battle: return BattleStep == BattleStep.Response ? CardTiming.None : CardTiming.Battle;
                default: return CardTiming.None;   // Pre, Income, Defence zar adımı, End, oyun sonu
            }
        }

        /// <summary>Kartın zamanlaması şu an uygun mu (enerjiye bakmadan)?</summary>
        public bool TimingAllows(PlayerState p, CardDef card) => (card.Timing & CurrentTimingFor(p)) != 0;

        /// <summary>Oyuncu şu an kart feda edebilir mi (karar sırası onda mı)?</summary>
        public bool CanSacrifice(PlayerState p) => CurrentTimingFor(p) != CardTiming.None;

        /// <summary>Kart şu an oynanabilir mi? reason: neden oynanamadığı.</summary>
        public bool CanPlay(PlayerState p, CardDef card, out string reason)
        {
            var timing = CurrentTimingFor(p);
            if (card.Timing == CardTiming.None) { reason = "Bu kart oynanmaz, yalnızca feda edilir."; return false; }
            if (timing == CardTiming.None) { reason = "Şu an kart oynayamazsın."; return false; }
            if ((card.Timing & timing) == 0)
            { reason = $"{CardColorInfo.Name(card.Color)} kart şu an oynanamaz (oynanabildiği yer: {CardTimingInfo.Describe(card.Timing)})."; return false; }
            if (p.Energy < card.Cost) { reason = $"Yetersiz enerji ({p.Energy}/{card.Cost})."; return false; }
            foreach (var e in card.Effects)
            {
                if (e.Kind == CardEffectKind.ExtraRoll && Phase == Phase.Battle)
                {
                    if (BattleStep != BattleStep.Roll) { reason = "Zar atma bitti."; return false; }
                    if (Dice.AllHeld) { reason = "Tüm zarlar tutulu."; return false; }
                }
                if (e.Kind == CardEffectKind.PreventDamage)
                {
                    // Yalnızca saldırıya uğrayan (pasif) oyuncu hasar engelleyebilir.
                    if (Pending == null || Pending.Fizzled || Pending.Outcome.Damage <= 0 || p != Opponent) { reason = "Engellenecek saldırı yok."; return false; }
                    if (Pending.Outcome.Unblockable) { reason = "Bu saldırı savunulamaz."; return false; }
                }
            }
            if (card.NeedsTarget && !HasAnyTarget(p, card, out reason)) return false;
            reason = null;
            return true;
        }

        public bool CanPlay(PlayerState p, CardDef card) => CanPlay(p, card, out _);

        /// <summary>
        /// Kartı oynar. Hedef seçtiren kartlarda target zorunludur (zar, yüz, oyuncu, efekt).
        /// Bedel o an elde olan enerjiden ödenir; artan enerji yok olur.
        /// </summary>
        public bool PlayCard(PlayerState p, int handIndex, CardTarget target = null)
        {
            if (handIndex < 0 || handIndex >= p.Hand.Count) return false;
            var card = p.Hand[handIndex];
            if (!CanPlay(p, card, out var reason)) { Log(reason); return false; }
            if (card.NeedsTarget && !IsValidTarget(p, card, target, out reason)) { Log(reason); return false; }

            p.SpendEnergy(card.Cost);
            ForgetSacrifices(p); // fedalar kesinleşti
            p.Hand.RemoveAt(handIndex);
            p.AddToDiscard(card, hidden: false);
            Log($"{p.Name} oynadı: {card.Name}");
            DiscardLeftoverEnergy(p); // enerji kalıcı değil: artan kısım yok olur
            CardPlayed?.Invoke(p, card);

            var foe = Players[1 - p.Index];
            foreach (var e in card.Effects)
            {
                if (e.NeedsTarget) ApplyTargetEffect(p, e, target);
                else ApplyEffect(p, foe, e);
            }
            p.Notify();
            if (AfterDirectEffect()) return true;
            OnResponseCardPlayed(p); // tepki penceresindeyse söz karşıya geçer
            return true;
        }

        public bool SacrificeCard(PlayerState p, int handIndex)
        {
            if (handIndex < 0 || handIndex >= p.Hand.Count) return false;
            if (!CanSacrifice(p)) return false;
            var card = p.Hand[handIndex];
            p.Hand.RemoveAt(handIndex);
            p.AddToDiscard(card, hidden: true); // feda edilen kart rakibe gösterilmez
            int gained = card.SacrificeValue;
            p.GainEnergy(gained);
            _sacrifices.Add(new SacrificeRecord(p, card, handIndex, gained));
            // Hangi kartın feda edildiği yazılmaz, yalnızca kazanılan enerji.
            Log($"{p.Name} bir kartını feda etti (+{gained} enerji).");
            CardSacrificed?.Invoke(p, card);
            return true;
        }

        /// <summary>Kullanılmayan enerji yok olur (enerji bir sonraki karta taşınmaz).</summary>
        private void DiscardLeftoverEnergy(PlayerState p)
        {
            if (p.Energy <= 0) return;
            Log($"{p.Name}: kullanılmayan {p.Energy} enerji yok oldu.");
            p.ResetEnergy();
        }

        // ---------------------------------------------------------- feda geri alma

        /// <summary>Geri alınabilir bir feda: kim, hangi kart, elde hangi sıradaydı.</summary>
        private readonly struct SacrificeRecord
        {
            public readonly PlayerState Player;
            public readonly CardDef Card;
            public readonly int HandIndex;
            public readonly int Gained;     // fedadan kazanılan enerji
            public SacrificeRecord(PlayerState p, CardDef c, int i, int gained) { Player = p; Card = c; HandIndex = i; Gained = gained; }
        }

        /// <summary>
        /// Bu aşamada yapılan fedalar (yığın: son eklenen en üstte).
        /// Aşama değişince ya da oyuncu enerji harcayınca boşaltılır, yani geri alma hakkı biter.
        /// </summary>
        private readonly System.Collections.Generic.List<SacrificeRecord> _sacrifices =
            new System.Collections.Generic.List<SacrificeRecord>();

        public event Action<PlayerState, CardDef> SacrificeUndone;

        /// <summary>Geri alınabilecek feda sayısı (bu oyuncu için).</summary>
        public int UndoableSacrifices(PlayerState p)
        {
            int n = 0;
            foreach (var s in _sacrifices) if (s.Player == p) n++;
            return n;
        }

        /// <summary>Oyuncunun son fedası şu an geri alınabilir mi?</summary>
        public bool CanUndoSacrifice(PlayerState p)
        {
            if (_sacrifices.Count == 0 || !CanSacrifice(p)) return false;
            var top = _sacrifices[_sacrifices.Count - 1];
            return top.Player == p
                && p.Energy >= top.Gained                   // kazanılan enerji hâlâ duruyor
                && p.Discard.Contains(top.Card);            // kart atılanlar yığınında (karıştırılmamış)
        }

        /// <summary>Son fedayı geri alır: kart ele döner, kazanılan enerji geri düşer.</summary>
        public bool UndoSacrifice(PlayerState p)
        {
            if (!CanUndoSacrifice(p)) return false;
            var top = _sacrifices[_sacrifices.Count - 1];
            _sacrifices.RemoveAt(_sacrifices.Count - 1);

            p.SyncDiscardFlags();
            int at = p.Discard.LastIndexOf(top.Card);
            p.Discard.RemoveAt(at);
            p.DiscardHidden.RemoveAt(at);
            // Kartı eski yerine koy (el o arada değiştiyse sona ekle).
            p.Hand.Insert(Math.Min(top.HandIndex, p.Hand.Count), top.Card);
            p.SpendEnergy(top.Gained);
            Log($"{p.Name} seçili kartının fedasını geri aldı (-{top.Gained} enerji).");
            SacrificeUndone?.Invoke(p, top.Card);
            return true;
        }

        /// <summary>Oyuncu enerji harcadığında onun fedaları artık geri alınamaz.</summary>
        private void ForgetSacrifices(PlayerState p) => _sacrifices.RemoveAll(s => s.Player == p);

        /// <summary>Aşama, adım ya da söz değişti: fedalar kesinleşir, kullanılmayan enerji yok olur.</summary>
        partial void OnPhaseChangedPartial(bool phaseChanged)
        {
            _sacrifices.Clear();
            // Enerji kalıcı değildir: bir sonraki aşamaya geçince kullanılmayan enerji yok olur.
            if (phaseChanged) foreach (var p in Players) DiscardLeftoverEnergy(p);
        }

        private void ApplyEffect(PlayerState self, PlayerState foe, CardEffect e)
        {
            switch (e.Kind)
            {
                case CardEffectKind.NextAttackBonus:
                    // Bekleyen bir saldırı varsa (tepki penceresi) bonus doğrudan ona eklenir.
                    if (self == Active && Pending != null && Pending.Outcome.Damage > 0)
                    {
                        Pending.BonusDamage += e.Amount;
                        Pending.Outcome.Damage += e.Amount;
                    }
                    else self.NextAttackBonus += e.Amount;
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
                    if (Phase == Phase.Battle && BattleStep == BattleStep.Roll) Dice.AddRolls(e.Amount);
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
