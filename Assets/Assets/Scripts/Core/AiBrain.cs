using System;
using System.Collections.Generic;

namespace ZarDuello.Core
{
    /// <summary>Basit bilgisayar rakibinin kararları. Görselden bağımsız ve test edilebilir.</summary>
    public static class AiBrain
    {
        public enum CardActionKind { None, Play, Sacrifice }

        public readonly struct CardAction
        {
            public readonly CardActionKind Kind;
            public readonly int HandIndex;
            public readonly CardTarget Target;   // hedef seçtiren kartlarda seçilen hedef
            public CardAction(CardActionKind kind, int index, CardTarget target = null) { Kind = kind; HandIndex = index; Target = target; }
            public static readonly CardAction None = new CardAction(CardActionKind.None, -1);
        }

        public enum ActionType { None, PlayCard, Sacrifice, GoToBattle, Roll, SetHolds, GoToAttack, SelectAbility, SkipAttack, DefenseRoll, Pass, EndTurn, UseProtection }

        public readonly struct AiAction
        {
            public readonly ActionType Type;
            public readonly int Index;
            public readonly bool[] Holds;
            public readonly CardTarget Target;
            /// <summary>Yetenek seçiminde harcanacak tokenler ve seçilen token ödülü.</summary>
            public readonly AbilityOptions Options;
            public AiAction(ActionType type, int index = -1, bool[] holds = null, CardTarget target = null, AbilityOptions options = null)
            { Type = type; Index = index; Holds = holds; Target = target; Options = options; }
            public override string ToString() => $"{Type}({Index})";
        }

        /// <summary>Bilgisayarın kahramanı: rakibinkinden farklı kahramanlardan rastgele biri.</summary>
        public static HeroDef ChooseHero(HeroDef opponentHero, IRandom rng)
        {
            var options = new List<HeroDef>();
            foreach (var h in HeroDatabase.All) if (h != opponentHero) options.Add(h);
            return options[rng.Range(0, options.Count)];
        }

        /// <summary>
        /// Karar veren oyuncu (Controller) için sıradaki tek eylem. Oyun bitmediyse her durumda
        /// bir eylem döner; tepki penceresinde en kötü ihtimalle "Pas" der, böylece asla takılmaz.
        /// </summary>
        public static AiAction Decide(MatchController m)
        {
            var self = m.Controller;

            // Tepki penceresi: işe yarar ve parası yeten bir kart varsa oyna, yoksa pas.
            if (m.Window != null)
            {
                // Koruma tokeni: gelen hasarın kayda değer bir kısmı hâlâ engellenmemişse kullan.
                if (m.CanUseProtection(self) && m.Pending.Outcome.Damage - m.TotalBlock >= 3)
                    return new AiAction(ActionType.UseProtection);
                var c = ChooseCardAction(m, self);
                if (c.Kind == CardActionKind.Play) return new AiAction(ActionType.PlayCard, c.HandIndex, null, c.Target);
                if (c.Kind == CardActionKind.Sacrifice) return new AiAction(ActionType.Sacrifice, c.HandIndex);
                return new AiAction(ActionType.Pass);
            }

            switch (m.Phase)
            {
                case Phase.Main1:
                case Phase.Main2:
                {
                    var c = ChooseCardAction(m, self);
                    if (c.Kind == CardActionKind.Play) return new AiAction(ActionType.PlayCard, c.HandIndex, null, c.Target);
                    if (c.Kind == CardActionKind.Sacrifice) return new AiAction(ActionType.Sacrifice, c.HandIndex);
                    return new AiAction(m.Phase == Phase.Main1 ? ActionType.GoToBattle : ActionType.EndTurn);
                }
                case Phase.Battle when m.BattleStep == BattleStep.Roll:
                {
                    if (!m.Dice.HasRolled) return new AiAction(ActionType.Roll);
                    if (GoodEnough(m) || !m.Dice.CanRoll)
                    {
                        // Atış bitti (ya da sonuç iyi): zarları kartla iyileştirmeyi dene.
                        var c = ChooseCardAction(m, self);
                        if (c.Kind == CardActionKind.Play) return new AiAction(ActionType.PlayCard, c.HandIndex, null, c.Target);
                        if (c.Kind == CardActionKind.Sacrifice) return new AiAction(ActionType.Sacrifice, c.HandIndex);
                        return new AiAction(ActionType.GoToAttack);
                    }
                    var holds = ChooseHolds(m);
                    for (int i = 0; i < holds.Length; i++)
                        if (holds[i] != m.Dice.IsHeld(i)) return new AiAction(ActionType.SetHolds, -1, holds);
                    if (m.Dice.AllHeld) return new AiAction(ActionType.GoToAttack);
                    return new AiAction(ActionType.Roll);
                }
                case Phase.Battle when m.BattleStep == BattleStep.Ability:
                {
                    int best = BestAbility(m, out _);
                    return best >= 0 ? new AiAction(ActionType.SelectAbility, best, null, null, ChooseAbilityOptions(m, best))
                                     : new AiAction(ActionType.SkipAttack);
                }
                case Phase.Defence when m.DefenceStep == DefenceStep.Roll:
                    return new AiAction(ActionType.DefenseRoll);
                default:
                    return new AiAction(ActionType.None);
            }
        }

        /// <summary>Kararı fiziksel zar olmadan (RNG ile) uygular. Testler ve simülasyon için.</summary>
        public static bool ExecuteHeadless(MatchController m, AiAction a)
        {
            var self = m.Controller;
            switch (a.Type)
            {
                case ActionType.PlayCard: return m.PlayCard(self, a.Index, a.Target);
                case ActionType.Sacrifice: return m.SacrificeCard(self, a.Index);
                case ActionType.GoToBattle: return m.GoToBattle();
                case ActionType.Roll: return m.RollWithRng();
                case ActionType.SetHolds:
                    for (int i = 0; i < a.Holds.Length; i++) m.Dice.SetHeld(i, a.Holds[i]);
                    return true;
                case ActionType.GoToAttack: return m.GoToAttack();
                case ActionType.SelectAbility: return m.SelectAbility(a.Index, a.Options);
                case ActionType.UseProtection: return m.UseProtection(self);
                case ActionType.SkipAttack: return m.SkipAttack();
                case ActionType.DefenseRoll: return m.DefenseRollWithRng();
                case ActionType.Pass: return m.Pass(self);
                case ActionType.EndTurn: return m.EndTurn(ChooseEndDiscards(m, self));
                default: return false;
            }
        }

        // ------------------------------------------------------------- yetenekler

        public static float AbilityValue(PlayerState self, AbilityOutcome o)
        {
            float v = o.Damage + o.Poison * 1.3f + o.Stun * 2f + o.Shield * 0.7f;
            int missing = self.MaxHp - self.Hp;
            v += Math.Min(o.Heal, missing) * (self.Hp < self.MaxHp / 2 ? 1.2f : 0.6f);
            if (o.Unblockable) v += 2f;
            if (o.NoDefenceRoll) v += 1.5f;
            if (o.ExtraAttack) v += 5f;                          // yeni bir atak: kabaca bir yetenek değeri
            if (o.ExtraAttackRollDice > 0) v += 5f * 0.5f;       // şansa bağlı yeni atak
            if (o.RemoveOwnStatus) v += self.Status(StatusType.Zehir) * 1.2f + self.Status(StatusType.Sersemletme) * 2f > 0 ? 2f : 0f;
            v += o.Draw * 0.8f;
            if (o.GainTokens != null) foreach (var (_, n) in o.GainTokens) v += n * 2f;   // token: kabaca 2 hasarlık değer
            if (o.TokenChoice != null) v += 2.5f;
            v += o.RewardRollDice * 2.5f;
            v += o.Kasirga * 1.5f;
            if (o.DiscardDamagePerCard > 0) v += 2f;
            return v;
        }

        /// <summary>Tur sonunda el sınırını aşan kartlardan en az işe yarayanlar atılır.</summary>
        public static List<int> ChooseEndDiscards(MatchController m, PlayerState self)
        {
            int over = m.HandOverflow(self);
            var list = new List<int>();
            if (over <= 0) return list;
            var foe = m.Players[1 - self.Index];
            var order = new List<int>();
            for (int i = 0; i < self.Hand.Count; i++) order.Add(i);
            order.Sort((a, b) => CardValue(self, foe, self.Hand[a], Phase.Main1).CompareTo(CardValue(self, foe, self.Hand[b], Phase.Main1)));
            list.AddRange(order.GetRange(0, over));
            return list;
        }

        /// <summary>
        /// Yetenek seçerken tokenler: hasar veren saldırıya tüm Büyü Çemberleri eklenir,
        /// hasar 6'yı geçiyorsa Ateş harcanır; seçimli ödülde en az sahip olunan token alınır.
        /// </summary>
        public static AbilityOptions ChooseAbilityOptions(MatchController m, int abilityIndex)
        {
            var self = m.Active;
            var o = self.Hero.Abilities[abilityIndex].Resolve(m.CurrentResult);
            var opt = new AbilityOptions();
            if (o.Damage > 0)
            {
                opt.Circles = self.Status(StatusType.BuyuCemberi);   // en fazla 1
                int dmg = o.Damage + self.NextAttackBonus + self.PermanentDamageBonus + opt.Circles * MatchController.CircleBonus;
                opt.Fire = !o.Unblockable && !o.NoDefenceRoll && self.Status(StatusType.Ates) > 0 && MatchController.FireApplies(dmg);
            }
            if (o.DiscardDamagePerCard > 0)
            {
                // Pazarlık: az işe yarayan kartları hasara çevir.
                var foe = m.Players[1 - self.Index];
                opt.DiscardCards = new List<int>();
                for (int i = 0; i < self.Hand.Count; i++)
                    if (CardValue(self, foe, self.Hand[i], m.Phase) < o.DiscardDamagePerCard) opt.DiscardCards.Add(i);
            }
            if (o.TokenChoice != null)
            {
                StatusType best = o.TokenChoice[0];
                foreach (var t in o.TokenChoice) if (self.Status(t) < self.Status(best)) best = t;
                opt.TokenPick = best;
            }
            return opt;
        }

        /// <summary>En değerli kullanılabilir yetenek; yoksa -1.</summary>
        public static int BestAbility(MatchController m, out float value)
        {
            value = 0;
            int best = -1;
            var r = m.CurrentResult;
            foreach (int i in m.AvailableAbilities())
            {
                float v = AbilityValue(m.Active, m.Active.Hero.Abilities[i].Resolve(r));
                if (v > value) { value = v; best = i; }
            }
            return best;
        }

        // ------------------------------------------------------------------ zar

        /// <summary>Bu değerdeki bir yetenek varsa atmayı bırakır.</summary>
        public const float GoodEnoughValue = 5f;

        /// <summary>Atmayı bırakmak için yeterince iyi bir sonuç var mı?</summary>
        public static bool GoodEnough(MatchController m)
        {
            BestAbility(m, out float v);
            return v >= GoodEnoughValue;
        }

        /// <summary>Plan başına yapılan sanal deneme sayısı.</summary>
        public const int HoldSamples = 60;

        /// <summary>
        /// Bir tutma planı: ya belirli yüzleri topla (üçlü, ful, "2 X + 2 Y" için)
        /// ya da bir seri penceresindeki her değerden bir zar tut.
        /// </summary>
        private sealed class HoldPlan
        {
            public bool[] Faces;        // yüz planı: tutulacak yüzler (indeks 1..6)
            public int WindowStart;     // seri planı: penceredeki ilk değer (0 = seri planı değil)
            public int WindowLength;

            public bool[] Keep(DiceFace[] values)
            {
                var holds = new bool[values.Length];
                var taken = new bool[7];
                for (int i = 0; i < values.Length; i++)
                {
                    int f = (int)values[i];
                    if (Faces != null) holds[i] = Faces[f];
                    else if (f >= WindowStart && f < WindowStart + WindowLength && !taken[f]) { taken[f] = true; holds[i] = true; }
                }
                return holds;
            }
        }

        /// <summary>
        /// Hangi zarların tutulacağı. Kahramandan bağımsızdır: her plan için kalan atış hakları
        /// HoldSamples kez sanal olarak oynanır (her atıştan sonra plana uyan zarlar tutulur) ve
        /// kahramanın yetenekleriyle ulaşılan ortalama değer hesaplanır. En iyi planın tuttuğu zarlar döner.
        /// </summary>
        public static bool[] ChooseHolds(MatchController m)
        {
            var values = m.Dice.Values;
            var self = m.Active;
            int rollsLeft = Math.Max(1, m.Dice.RollsLeft);
            int seed = SeedOf(values);

            bool[] best = new bool[values.Length];
            float bestScore = float.MinValue;
            foreach (var plan in Plans())
            {
                // Her plan aynı sanal zar dizisiyle denenir: karşılaştırma şansa değil plana bağlı olur.
                // Sabit tohum sayesinde aynı durumda hep aynı karar verilir (testler için).
                var rng = new Random(seed);
                float score = 0;
                for (int s = 0; s < HoldSamples; s++) score += Simulate(self, values, plan, rollsLeft, rng);
                if (score > bestScore + 0.001f) { bestScore = score; best = plan.Keep(values); }
            }
            return best;
        }

        /// <summary>Denenecek planlar: tek yüz, iki yüz ve seri pencereleri.</summary>
        private static IEnumerable<HoldPlan> Plans()
        {
            for (int f = 1; f <= 6; f++)
            {
                var one = new bool[7]; one[f] = true;
                yield return new HoldPlan { Faces = one };
                for (int g = f + 1; g <= 6; g++)
                {
                    var two = new bool[7]; two[f] = true; two[g] = true;
                    yield return new HoldPlan { Faces = two };
                }
            }
            foreach (var w in new[] { (1, 5), (2, 5), (1, 4), (2, 4), (3, 4) })
                yield return new HoldPlan { WindowStart = w.Item1, WindowLength = w.Item2 };
        }

        /// <summary>Planı kalan atışlar boyunca uygular; yeterince iyi sonuca ulaşınca durur.</summary>
        private static float Simulate(PlayerState self, DiceFace[] start, HoldPlan plan, int rolls, Random rng)
        {
            var faces = (DiceFace[])start.Clone();
            float value = 0;
            for (int r = 0; r < rolls; r++)
            {
                var holds = plan.Keep(faces);
                for (int i = 0; i < faces.Length; i++)
                    if (!holds[i]) faces[i] = (DiceFace)rng.Next(1, 7);
                value = BestValue(self, new DiceResult(faces, self.Hero.Dice));
                if (value >= GoodEnoughValue) break;
            }
            return value;
        }

        /// <summary>Bu zar sonucuyla kullanılabilecek en değerli yeteneğin değeri (yoksa 0).</summary>
        public static float BestValue(PlayerState self, DiceResult r)
        {
            float best = 0;
            foreach (var a in self.Hero.Abilities)
                if (a.IsMet(r)) best = Math.Max(best, AbilityValue(self, a.Resolve(r)));
            return best;
        }

        private static int SeedOf(DiceFace[] values)
        {
            int seed = 17;
            foreach (var v in values) seed = seed * 7 + (int)v;
            return seed;
        }

        // ---------------------------------------------------------------- kartlar

        public static float CardValue(PlayerState self, PlayerState foe, CardDef c, Phase phase)
        {
            float v = 0;
            foreach (var e in c.Effects)
            {
                switch (e.Kind)
                {
                    case CardEffectKind.NextAttackBonus: v += e.Amount * 0.9f; break;
                    case CardEffectKind.DirectDamage: v += e.Amount; break;
                    case CardEffectKind.Poison: v += e.Amount * 1.3f; break;
                    case CardEffectKind.Stun: v += foe.Status(StatusType.Sersemletme) > 0 ? 0.3f : 2f; break;
                    case CardEffectKind.Shield: v += e.Amount * 0.7f; break;
                    case CardEffectKind.Heal: v += Math.Min(e.Amount, self.MaxHp - self.Hp) * 0.9f; break;
                    case CardEffectKind.Cleanse:
                        v += self.Status(StatusType.Zehir) * 1.2f + self.Status(StatusType.Sersemletme) * 2f; break;
                    case CardEffectKind.Draw: v += e.Amount * 0.8f; break;
                    case CardEffectKind.ExtraRoll: v += phase == Phase.Battle ? 1.5f : 1f; break;
                    case CardEffectKind.PreventDamage: v += e.Amount; break;
                    case CardEffectKind.PermanentDamage: v += 4f; break;
                    case CardEffectKind.PermanentBlock: v += 3f; break;
                }
            }
            return v;
        }

        /// <summary>
        /// Main, Battle ya da tepki penceresinde tek bir kart eylemi seçer:
        /// değerli ve oynanabilir bir kartı (gerekirse hedefiyle) oynar; enerjisi yetmiyorsa
        /// en az işe yarayan kartı feda eder. Enerji kalıcı olmadığı için feda yalnızca
        /// hemen oynanacak bir kart için yapılır.
        /// </summary>
        public static CardAction ChooseCardAction(MatchController m, PlayerState self)
        {
            if (!m.CanSacrifice(self)) return CardAction.None;
            var hand = self.Hand;
            if (hand.Count == 0) return CardAction.None;

            // Rakibin saldırısına tepki veriyorsak gelen (henüz engellenmemiş) hasar.
            bool defense = m.Window != null && self != m.Active;
            int incoming = IncomingDamage(m);
            if (defense && incoming <= 0 && m.TargetDice == null) return CardAction.None; // engellenecek bir şey yok: pas

            // 1) Oynanabilir en değerli kart.
            int bestPlay = -1; float bestPlayV = 0.9f; CardTarget bestTarget = null;
            for (int i = 0; i < hand.Count; i++)
            {
                var c = hand[i];
                if (!m.CanPlay(self, c)) continue;
                float v = PlayValue(m, self, c, out var t);
                if (defense && incoming < 3 && IsDefensive(c)) v *= 0.3f; // küçük saldırıya karşı harcama
                if (v > bestPlayV) { bestPlayV = v; bestPlay = i; bestTarget = t; }
            }
            if (bestPlay >= 0) return new CardAction(CardActionKind.Play, bestPlay, bestTarget);

            // 2) Hedef kart için enerji gerekiyorsa en az işe yarayan kartı feda et.
            int target = -1; float targetV = 1.5f;
            for (int i = 0; i < hand.Count; i++)
            {
                var c = hand[i];
                if (!m.TimingAllows(self, c) || c.Cost <= self.Energy) continue;
                if (c.NeedsTarget && !m.HasAnyTarget(self, c, out _)) continue;
                int need = c.Cost - self.Energy, available = 0;
                for (int j = 0; j < hand.Count; j++) if (j != i) available += hand[j].SacrificeValue;
                if (available < need) continue;
                if (defense && incoming < 4 && IsDefensive(c)) continue;
                float v = PlayValue(m, self, c, out _);
                if (v > targetV) { targetV = v; target = i; }
            }
            if (target < 0) return CardAction.None;

            int worst = -1; float worstV = float.MaxValue;
            for (int i = 0; i < hand.Count; i++)
            {
                if (i == target) continue;
                float v = KeepValue(self, m.Players[1 - self.Index], hand[i]);
                if (v < worstV) { worstV = v; worst = i; }
            }
            return worst >= 0 && worstV < targetV ? new CardAction(CardActionKind.Sacrifice, worst) : CardAction.None;
        }

        private static bool IsDefensive(CardDef c)
        {
            foreach (var e in c.Effects)
                if (e.Kind == CardEffectKind.PreventDamage || e.Kind == CardEffectKind.Shield) return true;
            return false;
        }

        /// <summary>Saldırıya uğrayan oyuncuya gelecek, henüz engellenmemiş hasar.</summary>
        private static int IncomingDamage(MatchController m)
        {
            var pa = m.Pending;
            if (pa == null || pa.Fizzled || pa.Outcome.Unblockable) return 0;
            return Math.Max(0, pa.Outcome.Damage - (pa.DefenceRolled ? m.TotalBlock : 0));
        }

        /// <summary>Elde tutmanın değeri: düşük olan önce feda edilir (oynanmayan kartlar en önce).</summary>
        private static float KeepValue(PlayerState self, PlayerState foe, CardDef c)
        {
            if (c.Timing == CardTiming.None) return 0.1f * c.SacrificeValue; // ör. Değerli Ganimet
            return c.NeedsTarget ? 1.5f : CardValue(self, foe, c, Phase.Main1);
        }

        /// <summary>Kartı şimdi oynamanın değeri; hedef seçtiren kartlarda en iyi hedef de bulunur.</summary>
        public static float PlayValue(MatchController m, PlayerState self, CardDef c, out CardTarget target)
        {
            target = null;
            var foe = m.Players[1 - self.Index];
            float v = CardValue(self, foe, c, m.Phase);
            var te = c.TargetEffect;
            if (te == null) return v;
            float tv = te.Value.IsDiceEffect ? BestDiceTarget(m, self, te.Value, out target)
                                             : BestStatusTarget(m, self, te.Value, out target);
            return target == null ? 0f : v + tv;
        }

        // ------------------------------------------------------- zar hedefleri

        /// <summary>
        /// Verilen zar yüzleriyle "self" için durumun değeri:
        /// Battle'da yeteneğin değeri (aktif için +, pasif için −), Defence'ta engel + yansıtma (pasif için +).
        /// </summary>
        private static float DiceUtility(MatchController m, PlayerState self, DiceFace[] faces)
        {
            var r = new DiceResult(faces, m.Active.Hero.Dice);
            if (m.Phase == Phase.Battle)
            {
                float v;
                if (m.Pending == null) v = BestValue(m.Active, r);
                else if (!m.Pending.Ability.IsMet(r)) v = 0f;
                else
                {
                    var o = m.Pending.Ability.Resolve(r);
                    if (o.Damage > 0) o.Damage += m.Pending.BonusDamage;
                    v = AbilityValue(m.Active, o);
                }
                return self == m.Active ? v : -v;
            }
            if (m.Phase == Phase.Defence && m.Pending != null)
            {
                int dmg = m.Pending.Outcome.Damage;
                var d = MatchController.ScoreDefence(m.Opponent.Hero, faces);
                int block = d.Block + m.Opponent.PermanentBlockBonus + m.Pending.ExtraBlock;
                float v = Math.Min(dmg, block) + d.Reflect + d.Heal * 0.8f;
                return self == m.Opponent ? v : -v;
            }
            return 0f;
        }

        /// <summary>Zar kartı için en çok kazandıran hedef ve kazanç (hedef yoksa 0, target null).</summary>
        private static float BestDiceTarget(MatchController m, PlayerState self, CardEffect e, out CardTarget target)
        {
            target = null;
            var set = m.TargetDice;
            if (set == null) return 0f;
            var cur = set.Values;
            float baseU = DiceUtility(m, self, cur);
            float best = 0.5f; // küçük kazançlar için kart harcama
            int n = cur.Length;

            switch (e.Kind)
            {
                case CardEffectKind.SetDiceFace when e.Amount <= 1 || n < 2:
                    for (int i = 0; i < n; i++)
                    for (int f = 1; f <= 6; f++)
                    {
                        var c = (DiceFace[])cur.Clone(); c[i] = (DiceFace)f;
                        float g = DiceUtility(m, self, c) - baseU;
                        if (g > best) { best = g; target = new CardTarget { Dice = new[] { i }, Faces = new[] { (DiceFace)f } }; }
                    }
                    break;
                case CardEffectKind.SetDiceFace:
                    for (int i = 0; i < n; i++)
                    for (int j = i + 1; j < n; j++)
                    for (int f = 1; f <= 6; f++)
                    for (int h = 1; h <= 6; h++)
                    {
                        var c = (DiceFace[])cur.Clone(); c[i] = (DiceFace)f; c[j] = (DiceFace)h;
                        float g = DiceUtility(m, self, c) - baseU;
                        if (g > best)
                        {
                            best = g;
                            target = new CardTarget { Dice = new[] { i, j }, Faces = new[] { (DiceFace)f, (DiceFace)h } };
                        }
                    }
                    break;
                case CardEffectKind.AdjustDie:
                    for (int i = 0; i < n; i++)
                    foreach (int d in new[] { -1, 1 })
                    {
                        int v = (int)cur[i] + d;
                        if (v < 1 || v > 6) continue;
                        var c = (DiceFace[])cur.Clone(); c[i] = (DiceFace)v;
                        float g = DiceUtility(m, self, c) - baseU;
                        if (g > best) { best = g; target = new CardTarget { Dice = new[] { i }, Delta = d }; }
                    }
                    break;
                case CardEffectKind.CopyDie:
                    for (int i = 0; i < n; i++)
                    for (int src = 0; src < n; src++)
                    {
                        if (src == i || cur[src] == cur[i]) continue;
                        var c = (DiceFace[])cur.Clone(); c[i] = cur[src];
                        float g = DiceUtility(m, self, c) - baseU;
                        if (g > best) { best = g; target = new CardTarget { Dice = new[] { i }, Source = src }; }
                    }
                    break;
                case CardEffectKind.ForceReroll:
                    // Beklenen kazanç: zarın 6 yüzünün ortalaması.
                    for (int i = 0; i < n; i++)
                    {
                        float sum = 0;
                        for (int f = 1; f <= 6; f++)
                        {
                            var c = (DiceFace[])cur.Clone(); c[i] = (DiceFace)f;
                            sum += DiceUtility(m, self, c);
                        }
                        float g = sum / 6f - baseU;
                        if (g > best) { best = g; target = new CardTarget { Dice = new[] { i } }; }
                    }
                    break;
            }
            return target == null ? 0f : best;
        }

        // ---------------------------------------------------- durum hedefleri

        private static StatusType[] Statuses => MatchController.AllStatuses;

        /// <summary>Bir oyuncuda duran efektin "self" açısından değeri (iyi ise +).</summary>
        private static float StatusWorth(PlayerState self, PlayerState holder, StatusType s)
        {
            int n = holder.Status(s);
            float v = PlayerState.IsToken(s) ? 2.5f * n
                : s == StatusType.Kasirga ? -1f * n
                : s == StatusType.Kalkan ? 0.7f * n : s == StatusType.Zehir ? -1.2f * n : -2f * n;
            return holder == self ? v : -v;
        }

        private static float BestStatusTarget(MatchController m, PlayerState self, CardEffect e, out CardTarget target)
        {
            target = null;
            float best = 0.5f;
            foreach (var holder in m.Players)
            foreach (var s in Statuses)
            {
                if (holder.Status(s) <= 0 || !MatchController.CanTargetStatus(self, holder, s, e.Kind)) continue;
                var other = m.Players[1 - holder.Index];
                float now = StatusWorth(self, holder, s);
                // Kaldırma: efekt yok olur. Aktarma: efekt diğer oyuncuya geçer.
                float g = -now;
                if (e.Kind == CardEffectKind.TransferStatus)
                {
                    // Aynı efekt diğer oyuncuda dursaydı "self" için değeri.
                    int k = holder.Status(s);
                    float raw = s == StatusType.Kasirga ? -1f * k : s == StatusType.Kalkan ? 0.7f * k : s == StatusType.Zehir ? -1.2f * k : -2f * k;
                    g += other == self ? raw : -raw;
                }
                if (g > best) { best = g; target = new CardTarget { Player = holder.Index, Status = s }; }
            }
            // Muska: bekleyen saldırının bana vereceği efekti engelle.
            if (e.Kind == CardEffectKind.RemoveOrBlockStatus)
            {
                foreach (var s in new[] { StatusType.Zehir, StatusType.Sersemletme })
                {
                    if (!m.CanBlockIncoming(self, s, out _)) continue;
                    int k = s == StatusType.Zehir ? m.Pending.Outcome.Poison : m.Pending.Outcome.Stun;
                    float g = s == StatusType.Zehir ? 1.2f * k : 2f * k;
                    if (g > best) { best = g; target = new CardTarget { Status = s, BlockIncoming = true }; }
                }
            }
            return target == null ? 0f : best;
        }
    }
}
