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
            public CardAction(CardActionKind kind, int index) { Kind = kind; HandIndex = index; }
            public static readonly CardAction None = new CardAction(CardActionKind.None, -1);
        }

        public enum ActionType { None, PlayCard, Sacrifice, GoToBattle, Roll, SetHolds, GoToAttack, SelectAbility, SkipAttack, DefenseRoll, Pass, EndTurn }

        public readonly struct AiAction
        {
            public readonly ActionType Type;
            public readonly int Index;
            public readonly bool[] Holds;
            public AiAction(ActionType type, int index = -1, bool[] holds = null) { Type = type; Index = index; Holds = holds; }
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
                var c = ChooseCardAction(m, self);
                if (c.Kind == CardActionKind.Play) return new AiAction(ActionType.PlayCard, c.HandIndex);
                if (c.Kind == CardActionKind.Sacrifice) return new AiAction(ActionType.Sacrifice, c.HandIndex);
                return new AiAction(ActionType.Pass);
            }

            switch (m.Phase)
            {
                case Phase.Main1:
                case Phase.Main2:
                {
                    var c = ChooseCardAction(m, self);
                    if (c.Kind == CardActionKind.Play) return new AiAction(ActionType.PlayCard, c.HandIndex);
                    if (c.Kind == CardActionKind.Sacrifice) return new AiAction(ActionType.Sacrifice, c.HandIndex);
                    return new AiAction(m.Phase == Phase.Main1 ? ActionType.GoToBattle : ActionType.EndTurn);
                }
                case Phase.Battle when m.BattleStep == BattleStep.Roll:
                {
                    if (!m.Dice.HasRolled) return new AiAction(ActionType.Roll);
                    if (GoodEnough(m) || !m.Dice.CanRoll)
                    {
                        // Son çare: atış hakkı bittiyse ve iyi değilse ek atış kartı dene.
                        if (!GoodEnough(m) && m.Dice.RollsLeft == 0)
                        {
                            var c = ChooseCardAction(m, self);
                            if (c.Kind == CardActionKind.Play) return new AiAction(ActionType.PlayCard, c.HandIndex);
                        }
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
                    return best >= 0 ? new AiAction(ActionType.SelectAbility, best) : new AiAction(ActionType.SkipAttack);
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
                case ActionType.PlayCard: return m.PlayCard(self, a.Index);
                case ActionType.Sacrifice: return m.SacrificeCard(self, a.Index);
                case ActionType.GoToBattle: return m.GoToBattle();
                case ActionType.Roll: return m.RollWithRng();
                case ActionType.SetHolds:
                    for (int i = 0; i < a.Holds.Length; i++) m.Dice.SetHeld(i, a.Holds[i]);
                    return true;
                case ActionType.GoToAttack: return m.GoToAttack();
                case ActionType.SelectAbility: return m.SelectAbility(a.Index);
                case ActionType.SkipAttack: return m.SkipAttack();
                case ActionType.DefenseRoll: return m.DefenseRollWithRng();
                case ActionType.Pass: return m.Pass(self);
                case ActionType.EndTurn: return m.EndTurn();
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
            return v;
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
                value = BestValue(self, new DiceResult(faces));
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
        /// değerli ve oynanabilir bir kartı oynar; parası yetmiyorsa en değersiz kartı feda eder.
        /// </summary>
        public static CardAction ChooseCardAction(MatchController m, PlayerState self)
        {
            if (!m.CanSacrifice(self)) return CardAction.None;
            var foe = m.Players[1 - self.Index];
            var hand = self.Hand;
            if (hand.Count == 0) return CardAction.None;

            // Rakibin saldırısına tepki veriyorsak gelen (henüz engellenmemiş) hasar.
            bool defense = m.Window != null && self != m.Active;
            int incoming = 0;
            if (defense && m.Pending != null)
                incoming = Math.Max(0, m.Pending.Outcome.Damage - (m.Pending.DefenceRolled ? m.TotalBlock : 0));
            if (defense && incoming <= 0) return CardAction.None; // engellenecek bir şey yok: pas

            // 1) Oynanabilir en değerli kart.
            int bestPlay = -1; float bestPlayV = 0.9f;
            for (int i = 0; i < hand.Count; i++)
            {
                var c = hand[i];
                if (!m.CanPlay(self, c)) continue;
                float v = CardValue(self, foe, c, m.Phase);
                if (defense && incoming < 3) v *= 0.3f; // küçük saldırıya karşı harcama
                if (v > bestPlayV) { bestPlayV = v; bestPlay = i; }
            }
            if (bestPlay >= 0) return new CardAction(CardActionKind.Play, bestPlay);

            // 2) Hedef kart için enerji gerekirse en değersiz kartı feda et.
            int target = -1; float targetV = 1.5f;
            for (int i = 0; i < hand.Count; i++)
            {
                var c = hand[i];
                if (!m.TimingAllows(self, c) || c.Cost <= self.Energy) continue;
                int need = c.Cost - self.Energy;
                if (hand.Count - 1 < need) continue;
                float v = CardValue(self, foe, c, m.Phase);
                if (defense && incoming < 4) continue;
                if (v > targetV) { targetV = v; target = i; }
            }
            if (target < 0) return CardAction.None;

            int worst = -1; float worstV = float.MaxValue;
            for (int i = 0; i < hand.Count; i++)
            {
                if (i == target) continue;
                float v = CardValue(self, foe, hand[i], m.Phase);
                if (v < worstV) { worstV = v; worst = i; }
            }
            return worst >= 0 && worstV < targetV ? new CardAction(CardActionKind.Sacrifice, worst) : CardAction.None;
        }
    }
}
