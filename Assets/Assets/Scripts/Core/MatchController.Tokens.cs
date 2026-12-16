using System;

namespace ZarDuello.Core
{
    /// <summary>
    /// Büyücünün mekanikleri: tokenler (Koruma, Ateş, Büyü Çemberi) ve
    /// "kart feda edip zarı ±1" pasifi.
    /// </summary>
    public partial class MatchController
    {
        public const int CircleBonus = 4;
        /// <summary>Ateş tokeni: hasar en az bu kadarsa rakip savunma zarı atamaz (kart oynayabilir).</summary>
        public const int FireThreshold = 6;

        // ------------------------------------------------------------- saldırı tokenleri

        /// <summary>Yetenek seçilirken harcanan Büyü Çemberi ve Ateş tokenleri.</summary>
        private void ApplyAttackTokens(PendingAttack pending, AbilityOptions opt)
        {
            if (opt == null || pending.Outcome.Damage <= 0) return;
            int circles = Math.Min(opt.Circles, Active.Status(StatusType.BuyuCemberi));
            if (circles > 0)
            {
                Active.AddStatus(StatusType.BuyuCemberi, -circles);
                pending.BonusDamage += circles * CircleBonus;
                pending.Outcome.Damage += circles * CircleBonus;
                Log($"{Active.Name} {circles} Büyü Çemberi harcadı: +{circles * CircleBonus} hasar.");
            }
            if (opt.Fire && Active.Status(StatusType.Ates) > 0 && FireApplies(pending.Outcome.Damage))
            {
                Active.AddStatus(StatusType.Ates, -1);
                pending.FireUsed = true;
                pending.Outcome.NoDefenceRoll = true;
                Log($"{Active.Name} Ateş tokeni harcadı: rakip savunma zarı atamaz!");
            }
        }

        /// <summary>Ateş tokeni bu saldırıda işe yarar mı (hasar 6 ve üstü mü)?</summary>
        public static bool FireApplies(int damage) => damage >= FireThreshold;

        // ------------------------------------------------------------- yetenek ödülleri

        /// <summary>Yetenek uygulanınca saldıranın kazandığı kart ve tokenler.</summary>
        private void ApplyAbilityRewards(AbilityOutcome o)
        {
            if (o.Draw > 0) Draw(Active, o.Draw);
            if (o.GainToken.HasValue && o.GainTokenAmount > 0) GainToken(Active, o.GainToken.Value, o.GainTokenAmount);
            if (o.TokenChoice != null && Pending.TokenPick.HasValue) GainToken(Active, Pending.TokenPick.Value, 1);
            if (o.TokenRollDice > 0)
            {
                // Her zarın sembolü bir ödül: A Ateş, B Büyü Çemberi, C Koruma, D 2 kart.
                var faces = new DiceFace[o.TokenRollDice];
                for (int i = 0; i < faces.Length; i++) faces[i] = (DiceFace)Rng.Range(1, 7);
                Log($"{Pending.Ability.Name}: {FacesText(faces, Active.Hero.Dice)}");
                foreach (var f in faces)
                {
                    var sym = Active.Hero.Dice != null ? Active.Hero.Dice.Of(f) : DiceSymbols.Of(f);
                    switch (sym)
                    {
                        case DiceSymbol.A: GainToken(Active, StatusType.Ates, 1); break;
                        case DiceSymbol.B: GainToken(Active, StatusType.BuyuCemberi, 1); break;
                        case DiceSymbol.C: GainToken(Active, StatusType.Koruma, 1); break;
                        default: Draw(Active, 2); break;
                    }
                }
            }
        }

        private void GainToken(PlayerState p, StatusType t, int n)
        {
            p.AddStatus(t, n);
            Log($"{p.Name} {n} {StatusName(t)} tokeni kazandı.");
        }

        // ------------------------------------------------------------- Koruma tokeni

        /// <summary>Koruma tokeni şu an kullanılabilir mi? Savunma kartının oynanabildiği her an kullanılır.</summary>
        public bool CanUseProtection(PlayerState p, out string reason)
        {
            reason = null;
            if (p.Status(StatusType.Koruma) <= 0) { reason = "Koruma tokenin yok."; return false; }
            if (Window == null || Window.Holder != p.Index) { reason = "Şu an söz sende değil."; return false; }
            if (Pending == null || Pending.Fizzled || Pending.Outcome.Damage <= 0 || p != Opponent) { reason = "Engellenecek saldırı yok."; return false; }
            if (Pending.Outcome.Unblockable) { reason = "Bu saldırı savunulamaz."; return false; }
            if (Pending.ProtectionUsed) { reason = "Bu saldırıya zaten Koruma kullandın."; return false; }
            return true;
        }

        public bool CanUseProtection(PlayerState p) => CanUseProtection(p, out _);

        /// <summary>Koruma tokeni: savunma kartı yerine oynanır, saldırının yarısını (yukarı yuvarlanır) engeller.</summary>
        public bool UseProtection(PlayerState p)
        {
            if (!CanUseProtection(p, out var reason)) { Log(reason); return false; }
            p.AddStatus(StatusType.Koruma, -1);
            Pending.ProtectionUsed = true;
            Log($"{p.Name} Koruma tokeni kullandı: saldırının yarısı engellenecek.");
            OnResponseCardPlayed(p); // savunma kartı gibi: söz karşıya geçer
            return true;
        }

        /// <summary>Koruma tokeninin engellediği miktar: hasarın yarısı, yukarı yuvarlanır.</summary>
        private int ProtectionBlock => Pending != null && Pending.ProtectionUsed ? (Pending.Outcome.Damage + 1) / 2 : 0;

        // ------------------------------------------------------------- pasif: zar bükme

        /// <summary>Oyuncu pasifiyle kendi zarlarını şu an değiştirebilir mi?</summary>
        public bool CanNudgeDice(PlayerState p, out string reason)
        {
            reason = null;
            if (p.Hero?.Passive == null || p.Hero.Passive.Kind != PassiveKind.NudgeDie) { reason = "Bu kahramanın böyle bir pasifi yok."; return false; }
            if (!CanSacrifice(p)) { reason = "Şu an karar sırası sende değil."; return false; }
            if (TargetDice == null || TargetDiceOwner != p) { reason = "Değiştirilecek kendi zarın yok."; return false; }
            if (p.Hand.Count == 0) { reason = "Feda edecek kartın yok."; return false; }
            return true;
        }

        public bool CanNudgeDice(PlayerState p) => CanNudgeDice(p, out _);

        /// <summary>Pasif: bir kart feda edilir (enerji vermez), kendi zarlarından biri 1 artar ya da azalır.</summary>
        public bool NudgeDie(PlayerState p, int handIndex, int dieIndex, int delta)
        {
            if (!CanNudgeDice(p, out var reason)) { Log(reason); return false; }
            var set = TargetDice;
            if (handIndex < 0 || handIndex >= p.Hand.Count || dieIndex < 0 || dieIndex >= set.Count) return false;
            if (delta != 1 && delta != -1) return false;
            int v = (int)set[dieIndex] + delta;
            if (v < 1 || v > 6) { Log("Zar 1'in altına ya da 6'nın üstüne çıkamaz."); return false; }

            var card = p.Hand[handIndex];
            p.Hand.RemoveAt(handIndex);
            p.Discard.Add(card);
            CardSacrificed?.Invoke(p, card);
            set.SetValue(dieIndex, (DiceFace)v);
            Log($"{p.Name} {card.Name} kartını feda etti: {dieIndex + 1}. zar {(delta > 0 ? "+1" : "-1")} → {DiceFaceInfo.Name((DiceFace)v, p.Hero.Dice)}");
            p.Notify();
            AfterDiceChangedByCard();
            return true;
        }
    }
}
