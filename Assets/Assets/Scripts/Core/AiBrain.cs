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

        public enum ActionType { None, PlayCard, Sacrifice, GoToRoll, Roll, SetHolds, GoToAttack, SelectAbility, SkipAttack, DefenseRoll, EndTurn }

        public readonly struct AiAction
        {
            public readonly ActionType Type;
            public readonly int Index;
            public readonly bool[] Holds;
            public AiAction(ActionType type, int index = -1, bool[] holds = null) { Type = type; Index = index; Holds = holds; }
            public override string ToString() => $"{Type}({Index})";
        }

        /// <summary>Karar veren oyuncu (Controller) için sıradaki tek eylem.</summary>
        public static AiAction Decide(MatchController m)
        {
            var self = m.Controller;
            switch (m.Phase)
            {
                case Phase.Main1:
                case Phase.Main2:
                {
                    var c = ChooseCardAction(m, self);
                    if (c.Kind == CardActionKind.Play) return new AiAction(ActionType.PlayCard, c.HandIndex);
                    if (c.Kind == CardActionKind.Sacrifice) return new AiAction(ActionType.Sacrifice, c.HandIndex);
                    return new AiAction(m.Phase == Phase.Main1 ? ActionType.GoToRoll : ActionType.EndTurn);
                }
                case Phase.Roll:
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
                case Phase.Attack:
                {
                    int best = BestAbility(m, out _);
                    return best >= 0 ? new AiAction(ActionType.SelectAbility, best) : new AiAction(ActionType.SkipAttack);
                }
                case Phase.Defense:
                {
                    var c = ChooseCardAction(m, self);
                    if (c.Kind == CardActionKind.Play) return new AiAction(ActionType.PlayCard, c.HandIndex);
                    if (c.Kind == CardActionKind.Sacrifice) return new AiAction(ActionType.Sacrifice, c.HandIndex);
                    return new AiAction(ActionType.DefenseRoll);
                }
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
                case ActionType.GoToRoll: return m.GoToRoll();
                case ActionType.Roll: return m.RollWithRng();
                case ActionType.SetHolds:
                    for (int i = 0; i < a.Holds.Length; i++) m.Dice.SetHeld(i, a.Holds[i]);
                    return true;
                case ActionType.GoToAttack: return m.GoToAttack();
                case ActionType.SelectAbility: return m.SelectAbility(a.Index);
                case ActionType.SkipAttack: return m.SkipAttack();
                case ActionType.DefenseRoll: return m.DefenseRollWithRng();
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

        /// <summary>Atmayı bırakmak için yeterince iyi bir sonuç var mı?</summary>
        public static bool GoodEnough(MatchController m)
        {
            BestAbility(m, out float v);
            return v >= 5f;
        }

        /// <summary>Hangi zarların tutulacağı. Seri ya da en kalabalık yüze göre karar verir.</summary>
        public static bool[] ChooseHolds(MatchController m)
        {
            var values = m.Dice.Values;
            var holds = new bool[values.Length];
            var r = new DiceResult(values);

            // Seri adayı: 1-5 ya da 2-6 penceresinde kaç farklı değer var?
            int bestStart = 1, bestDistinct = 0;
            for (int start = 1; start <= 2; start++)
            {
                int d = 0;
                for (int f = start; f < start + 5; f++) if (r.Count((DiceFace)f) > 0) d++;
                if (d > bestDistinct) { bestDistinct = d; bestStart = start; }
            }

            // Aynı yüz adayı: Kalp yalnızca can azken değerli.
            DiceFace bestFace = DiceFace.Kilic;
            float bestScore = -1;
            foreach (DiceFace f in new[] { DiceFace.Kilic, DiceFace.Kurukafa, DiceFace.Kalkan, DiceFace.Kalp })
            {
                float w = f == DiceFace.Kilic ? 1.1f : f == DiceFace.Kurukafa ? 1.05f : f == DiceFace.Kalkan ? 0.9f
                    : (m.Active.Hp < m.Active.MaxHp * 0.6f ? 1.15f : 0.5f);
                float score = r.Count(f) * w;
                if (score > bestScore) { bestScore = score; bestFace = f; }
            }

            if (bestDistinct >= 4 && r.Count(bestFace) < 4)
            {
                var taken = new bool[7];
                for (int i = 0; i < values.Length; i++)
                {
                    int f = (int)values[i];
                    if (f >= bestStart && f < bestStart + 5 && !taken[f]) { taken[f] = true; holds[i] = true; }
                }
            }
            else
            {
                for (int i = 0; i < values.Length; i++) holds[i] = values[i] == bestFace;
            }
            return holds;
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
                    case CardEffectKind.ExtraRoll: v += phase == Phase.Roll ? 1.5f : 1f; break;
                    case CardEffectKind.PreventDamage: v += e.Amount; break;
                    case CardEffectKind.PermanentDamage: v += 4f; break;
                    case CardEffectKind.PermanentBlock: v += 3f; break;
                }
            }
            return v;
        }

        /// <summary>
        /// Kart oynama ya da savunma aşamasında tek bir kart eylemi seçer:
        /// değerli ve oynanabilir bir kartı oynar; parası yetmiyorsa en değersiz kartı feda eder.
        /// </summary>
        public static CardAction ChooseCardAction(MatchController m, PlayerState self)
        {
            if (!m.CanSacrifice(self)) return CardAction.None;
            var foe = m.Players[1 - self.Index];
            var hand = self.Hand;
            if (hand.Count == 0) return CardAction.None;

            bool defense = m.Phase == Phase.Defense;
            int incoming = defense && m.Pending != null ? m.Pending.Outcome.Damage : 0;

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
                bool timingOk = defense ? (c.Timing & CardTiming.Defense) != 0
                    : (m.Phase == Phase.Roll ? (c.Timing & CardTiming.Roll) != 0 : (c.Timing & CardTiming.Main) != 0);
                if (!timingOk || c.Cost <= self.Energy) continue;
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
