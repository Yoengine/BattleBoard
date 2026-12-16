using System;

namespace ZarDuello.Core
{
    /// <summary>
    /// Kahramanlara özel mekanikler: Büyücünün tokenleri (Koruma, Ateş, Büyü Çemberi) ve
    /// "kart feda edip zarı ±1" pasifi; Çöl Tüccarı'nın Kervan, Su, Kasırga ve kart atarak hasarı.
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
            ApplyDiscardForDamage(pending, opt);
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

        /// <summary>
        /// Yetenek uygulanınca saldıranın kazandığı kart ve tokenler, ödül zarları.
        /// Ödül zarı hasar ya da Kasırga eklerse bekleyen saldırının sonucu güncellenir.
        /// </summary>
        private AbilityOutcome ApplyAbilityRewards(AbilityOutcome o)
        {
            if (o.Draw > 0) Draw(Active, o.Draw);
            if (o.GainTokens != null) foreach (var (t, n) in o.GainTokens) GainToken(Active, t, n);
            if (o.TokenChoice != null && Pending.TokenPick.HasValue) GainToken(Active, Pending.TokenPick.Value, 1);
            if (o.RewardRollDice > 0 && o.RewardTable != null)
            {
                var faces = new DiceFace[o.RewardRollDice];
                for (int i = 0; i < faces.Length; i++) faces[i] = (DiceFace)Rng.Range(1, 7);
                Log($"{Pending.Ability.Name}: {FacesText(faces, Active.Hero.Dice)}");
                foreach (var f in faces)
                {
                    var sym = Active.Hero.Dice != null ? Active.Hero.Dice.Of(f) : DiceSymbols.Of(f);
                    var rw = o.RewardTable[(int)sym];
                    if (rw.Token.HasValue) GainToken(Active, rw.Token.Value, 1);
                    if (rw.Draw > 0) Draw(Active, rw.Draw);
                    if (rw.Damage > 0) { o.Damage += rw.Damage; Log($"Saldırıya +{rw.Damage} hasar."); }
                    o.Kasirga += rw.Kasirga;
                }
                Pending.Outcome = o;
            }
            return o;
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

        // ------------------------------------------------------------- Çöl Tüccarı

        public const int WaterHeal = 2;
        public const int KasirgaPerHandLimit = 3;

        /// <summary>Kart atarak hasar (Pazarlık): seçilen kartlar atılır, her biri hasara eklenir.</summary>
        private void ApplyDiscardForDamage(PendingAttack pending, AbilityOptions opt)
        {
            int per = pending.Outcome.DiscardDamagePerCard;
            if (per <= 0 || opt.DiscardCards == null || opt.DiscardCards.Count == 0) return;
            // Büyük sıradan küçüğe at: sıralar kaymasın.
            var idx = new System.Collections.Generic.List<int>(opt.DiscardCards);
            idx.Sort(); idx.Reverse();
            int n = 0, last = -1;
            foreach (int i in idx)
            {
                if (i == last || i < 0 || i >= Active.Hand.Count) continue;
                last = i;
                var c = Active.Hand[i];
                Active.Hand.RemoveAt(i);
                Active.Discard.Add(c);
                n++;
            }
            if (n == 0) return;
            pending.BonusDamage += n * per;
            pending.Outcome.Damage += n * per;
            Active.Notify();
            Log($"{Active.Name} {n} kart attı: +{n * per} hasar.");
        }

        /// <summary>Pre: Su tokeni başına 2 can.</summary>
        private void ApplyWater()
        {
            int su = Active.Status(StatusType.Su);
            if (su <= 0) return;
            int h = Active.Heal(su * WaterHeal);
            Log($"{Active.Name} Su tokeninden {h} can kazandı.");
            Healed?.Invoke(Active, h);
        }

        /// <summary>Tur sonunda eldeki fazla kart sayısı (el sınırını aşan).</summary>
        public int HandOverflow(PlayerState p) => Math.Max(0, p.Hand.Count - HandLimitOf(p));

        /// <summary>
        /// End: el, el sınırına indirilir. discard verilirse o kartlar atılır (tam fazlalık kadar olmalı),
        /// verilmezse elin sonundaki kartlar atılır.
        /// </summary>
        private void DiscardDownToLimit(PlayerState p, System.Collections.Generic.IList<int> discard)
        {
            int over = HandOverflow(p);
            if (over <= 0) return;
            var idx = new System.Collections.Generic.List<int>();
            if (discard != null)
                foreach (int i in discard) if (i >= 0 && i < p.Hand.Count && !idx.Contains(i)) idx.Add(i);
            for (int i = p.Hand.Count - 1; idx.Count < over && i >= 0; i--) if (!idx.Contains(i)) idx.Add(i);
            idx.Sort(); idx.Reverse();
            var names = new System.Collections.Generic.List<string>();
            foreach (int i in idx.GetRange(0, over))
            {
                var c = p.Hand[i];
                p.Hand.RemoveAt(i);
                p.Discard.Add(c);
                names.Add(c.Name);
            }
            p.Notify();
            Log($"{p.Name} el sınırını ({HandLimitOf(p)}) aştı, attı: {string.Join(", ", names)}.");
        }
    }
}
