using System;
using System.Collections.Generic;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>
    /// Kahramanlara özel seçimler HUD'daki seçim panelinde sorulur: Kara Büyücünün token harcaması,
    /// token ödülü ve pasif "zar bükme"; Çöl Tüccarı'nın kart atarak hasarı; tur sonu el sınırı.
    /// </summary>
    public static class MageFlow
    {
        // ------------------------------------------------------------- yetenek seçimi

        /// <summary>Bu yetenek seçilirken oyuncuya sorulacak bir şey var mı?</summary>
        public static bool NeedsOptions(MatchController m, int abilityIndex)
        {
            var self = m.Active;
            var o = self.Hero.Abilities[abilityIndex].Resolve(m.CurrentResult);
            if (o.TokenChoice != null) return true;
            if (o.DiscardDamagePerCard > 0 && self.Hand.Count > 0) return true;
            return o.Damage > 0 && (self.Status(StatusType.BuyuCemberi) > 0 || self.Status(StatusType.Ates) > 0);
        }

        /// <summary>Büyü Çemberi sayısı → Ateş → token ödülü sırasıyla sorar, sonunda done(options) çağrılır.</summary>
        public static void AskAbilityOptions(GameDirector director, HudView hud, int abilityIndex, Action<AbilityOptions> done)
        {
            var m = director.Match;
            var self = m.Active;
            var ability = self.Hero.Abilities[abilityIndex];
            var o = ability.Resolve(m.CurrentResult);
            var opt = new AbilityOptions();
            int baseDamage = o.Damage + self.NextAttackBonus + self.PermanentDamageBonus;

            void AskPick()
            {
                if (o.TokenChoice == null) { done(opt); return; }
                var options = new List<(string, Action)>();
                foreach (var t in o.TokenChoice)
                {
                    var tok = t;
                    options.Add(($"{MatchController.StatusName(tok)} tokeni", () => { opt.TokenPick = tok; done(opt); }));
                }
                hud.ShowChoice($"{ability.Name}: hangi tokeni alacaksın?", options, director.CancelChoice);
            }

            void AskFire()
            {
                int dmg = baseDamage + opt.Circles * MatchController.CircleBonus;
                if (o.Damage <= 0 || o.Unblockable || o.NoDefenceRoll || self.Status(StatusType.Ates) == 0 || !MatchController.FireApplies(dmg)) { AskPick(); return; }
                hud.ShowChoice($"{ability.Name} ({dmg} hasar): Ateş tokeni harcansın mı? Rakip savunma zarı atamaz.", new List<(string, Action)>
                {
                    ("Evet, Ateş harca", () => { opt.Fire = true; AskPick(); }),
                    ("Hayır", AskPick),
                }, director.CancelChoice);
            }

            void AskCircles()
            {
                int circles = o.Damage > 0 ? self.Status(StatusType.BuyuCemberi) : 0;
                if (circles == 0) { AskFire(); return; }
                var list = new List<(string, Action)>();
                for (int n = 0; n <= circles; n++)
                {
                    int k = n;
                    list.Add((k == 0 ? "Çember harcama" : $"{k} Çember (+{k * MatchController.CircleBonus} hasar)",
                        () => { opt.Circles = k; AskFire(); }));
                }
                hud.ShowChoice($"{ability.Name} ({baseDamage} hasar): kaç Büyü Çemberi harcayacaksın?", list, director.CancelChoice);
            }

            if (o.DiscardDamagePerCard > 0 && self.Hand.Count > 0)
            {
                // Pazarlık: istediğin kadar kart at, her kart hasar ekler.
                AskCards(director, hud, self, $"{ability.Name}: atılacak kartları seç (kart başına +{o.DiscardDamagePerCard} hasar)",
                    0, self.Hand.Count, picked => { opt.DiscardCards = picked; AskCircles(); });
                return;
            }
            AskCircles();
        }

        /// <summary>
        /// Elden kart seçtirir (birer birer işaretlenir). min..max arası seçilince "Tamam" çıkar;
        /// min == max ise tam o kadar seçilince biter.
        /// </summary>
        public static void AskCards(GameDirector director, HudView hud, PlayerState p, string title, int min, int max, Action<List<int>> done)
        {
            var picked = new List<int>();
            void Show()
            {
                if (min == max && picked.Count == max) { done(picked); return; }
                var options = new List<(string, Action)>();
                for (int i = 0; i < p.Hand.Count; i++)
                {
                    int h = i;
                    bool on = picked.Contains(h);
                    if (!on && picked.Count >= max) continue;
                    options.Add(((on ? "✓ " : "") + p.Hand[h].Name, () => { if (on) picked.Remove(h); else picked.Add(h); Show(); }));
                }
                if (min != max && picked.Count >= min) options.Add(($"Tamam ({picked.Count} kart)", () => done(picked)));
                hud.ShowChoice($"{title} [{picked.Count}/{(min == max ? max : p.Hand.Count)}]", options, director.CancelChoice);
            }
            Show();
        }

        // ------------------------------------------------------------- pasif: zar bükme

        /// <summary>Zar → +1/-1 → feda edilecek kart sorulur, sonra MatchController.NudgeDie uygulanır.</summary>
        public static void AskNudge(GameDirector director, HudView hud, PlayerState p, Action<int, int, int> done)
        {
            var m = director.Match;
            var set = m.TargetDice;
            string title = p.Hero.Passive.Name;

            void AskCard(int die, int delta)
            {
                var options = new List<(string, Action)>();
                for (int i = 0; i < p.Hand.Count; i++)
                {
                    int h = i;
                    options.Add(($"Feda: {p.Hand[i].Name}", () => done(h, die, delta)));
                }
                hud.ShowChoice($"{title}: hangi kartı feda edeceksin?", options, director.CancelChoice);
            }

            void AskDelta(int die)
            {
                int v = (int)set[die];
                var options = new List<(string, Action)>();
                if (v < 6) options.Add(($"+1 → {DiceFaceInfo.Name((DiceFace)(v + 1), p.Hero.Dice)}", () => AskCard(die, 1)));
                if (v > 1) options.Add(($"-1 → {DiceFaceInfo.Name((DiceFace)(v - 1), p.Hero.Dice)}", () => AskCard(die, -1)));
                hud.ShowChoice($"{title}: zar artsın mı azalsın mı?", options, director.CancelChoice);
            }

            var dice = new List<(string, Action)>();
            for (int i = 0; i < set.Count; i++)
            {
                int d = i;
                dice.Add(($"{i + 1}. zar: {DiceFaceInfo.Name(set[i], p.Hero.Dice)}", () => AskDelta(d)));
            }
            hud.ShowChoice($"{title}: hangi zarı değiştireceksin?", dice, director.CancelChoice);
        }
    }
}
