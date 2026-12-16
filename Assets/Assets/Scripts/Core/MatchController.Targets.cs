using System;

namespace ZarDuello.Core
{
    /// <summary>
    /// Hedef seçtiren kartlar: zar değiştirme (yüz seçme, ±1, kopyalama, yeniden attırma)
    /// ve durum efekti kaldırma / aktarma.
    /// </summary>
    public partial class MatchController
    {
        /// <summary>
        /// Kartların etki edebileceği zarlar: Battle'da (atıldıktan sonra) saldırı zarları,
        /// Defence'ta (savunma zarı atıldıktan sonra) savunma zarları. Yoksa null.
        /// </summary>
        public DiceSet TargetDice
        {
            get
            {
                if (Phase == Phase.Battle && Dice.HasRolled) return Dice;
                if (Phase == Phase.Defence && Pending != null && Pending.DefenceRolled) return DefenseDice;
                return null;
            }
        }

        /// <summary>TargetDice'ın sahibi: Battle'da aktif, Defence'ta pasif oyuncu.</summary>
        public PlayerState TargetDiceOwner => Phase == Phase.Defence ? Opponent : Active;

        public static readonly StatusType[] AllStatuses =
            { StatusType.Zehir, StatusType.Sersemletme, StatusType.Kalkan, StatusType.Koruma, StatusType.Ates, StatusType.BuyuCemberi,
              StatusType.Kervan, StatusType.Su, StatusType.Kasirga };

        /// <summary>
        /// Kart bu efekti hedefleyebilir mi? Tokenler yalnızca rakipten kaldırılabilir (aktarılamaz).
        /// </summary>
        public static bool CanTargetStatus(PlayerState user, PlayerState holder, StatusType s, CardEffectKind kind) =>
            !PlayerState.IsToken(s) || (holder != user && kind != CardEffectKind.TransferStatus);

        /// <summary>Kartın şu an seçilebilecek en az bir hedefi var mı?</summary>
        public bool HasAnyTarget(PlayerState p, CardDef card, out string reason)
        {
            reason = null;
            var te = card.TargetEffect;
            if (te == null) return true;
            var e = te.Value;

            if (e.IsDiceEffect)
            {
                if (TargetDice == null) { reason = "Etki edilecek zar yok."; return false; }
                return ScopeAllows(p, e.Scope, out reason);
            }

            // Muska: sana gelen bir efekt de engellenebilir.
            if (e.Kind == CardEffectKind.RemoveOrBlockStatus && CanBlockIncoming(p, StatusType.Zehir, out _)) return true;
            if (e.Kind == CardEffectKind.RemoveOrBlockStatus && CanBlockIncoming(p, StatusType.Sersemletme, out _)) return true;

            // Durum efekti kartları: herhangi bir oyuncuda en az bir efekt olmalı.
            foreach (var pl in Players)
                foreach (var st in AllStatuses)
                    if (pl.Status(st) > 0 && CanTargetStatus(p, pl, st, e.Kind)) return true;
            reason = "Kaldırılacak durum efekti yok.";
            return false;
        }

        private bool ScopeAllows(PlayerState p, DiceScope scope, out string reason)
        {
            reason = null;
            if (scope == DiceScope.Own && TargetDiceOwner != p) { reason = "Bu kart yalnızca kendi zarlarına etki eder."; return false; }
            if (scope == DiceScope.Opponent && TargetDiceOwner == p) { reason = "Bu kart yalnızca rakibin zarlarına etki eder."; return false; }
            return true;
        }

        /// <summary>Seçilen hedef bu kart için geçerli mi?</summary>
        public bool IsValidTarget(PlayerState p, CardDef card, CardTarget t, out string reason)
        {
            reason = null;
            var te = card.TargetEffect;
            if (te == null) return true;
            if (t == null) { reason = "Hedef seçilmedi."; return false; }
            var e = te.Value;
            if (!HasAnyTarget(p, card, out reason)) return false;

            var set = TargetDice;
            bool InRange(int i) => set != null && i >= 0 && i < set.Count;

            switch (e.Kind)
            {
                case CardEffectKind.SetDiceFace:
                {
                    int need = Math.Min(e.Amount, set.Count);
                    if (t.Dice.Length != need || t.Faces.Length != need) { reason = $"{need} zar ve yüz seçmelisin."; return false; }
                    for (int i = 0; i < need; i++)
                    {
                        if (!InRange(t.Dice[i])) { reason = "Geçersiz zar."; return false; }
                        if (Array.IndexOf(t.Dice, t.Dice[i]) != i) { reason = "Aynı zarı iki kez seçemezsin."; return false; }
                        if ((int)t.Faces[i] < 1 || (int)t.Faces[i] > 6) { reason = "Geçersiz yüz."; return false; }
                    }
                    return true;
                }
                case CardEffectKind.AdjustDie:
                {
                    if (t.Dice.Length != 1 || !InRange(t.Dice[0])) { reason = "Bir zar seçmelisin."; return false; }
                    if (t.Delta != 1 && t.Delta != -1) { reason = "Zar 1 artırılır ya da 1 azaltılır."; return false; }
                    int v = (int)set[t.Dice[0]] + t.Delta;
                    if (v < 1 || v > 6) { reason = "Zar 1'in altına ya da 6'nın üstüne çıkamaz."; return false; }
                    return true;
                }
                case CardEffectKind.CopyDie:
                    if (t.Dice.Length != 1 || !InRange(t.Dice[0]) || !InRange(t.Source)) { reason = "Değişecek zarı ve örnek zarı seç."; return false; }
                    if (t.Source == t.Dice[0]) { reason = "İki farklı zar seçmelisin."; return false; }
                    return true;
                case CardEffectKind.ForceReroll:
                    if (t.Dice.Length != 1 || !InRange(t.Dice[0])) { reason = "Bir zar seçmelisin."; return false; }
                    return true;
                case CardEffectKind.RemoveOrBlockStatus when t.BlockIncoming:
                    return CanBlockIncoming(p, t.Status, out reason);
                case CardEffectKind.RemoveStatus:
                case CardEffectKind.TransferStatus:
                case CardEffectKind.RemoveOrBlockStatus:
                    if (t.Player != 0 && t.Player != 1) { reason = "Bir oyuncu seçmelisin."; return false; }
                    if (Players[t.Player].Status(t.Status) <= 0) { reason = "Bu oyuncuda o efekt yok."; return false; }
                    if (!CanTargetStatus(p, Players[t.Player], t.Status, e.Kind)) { reason = "Tokenler yalnızca rakipten kaldırılabilir."; return false; }
                    return true;
            }
            return true;
        }

        private void ApplyTargetEffect(PlayerState self, CardEffect e, CardTarget t)
        {
            var set = TargetDice;
            switch (e.Kind)
            {
                case CardEffectKind.SetDiceFace:
                    for (int i = 0; i < t.Dice.Length; i++)
                    {
                        set.SetValue(t.Dice[i], t.Faces[i]);
                        Log($"{t.Dice[i] + 1}. zar → {DiceFaceInfo.Name(t.Faces[i], TargetDiceOwner.Hero.Dice)}");
                    }
                    AfterDiceChangedByCard();
                    break;

                case CardEffectKind.AdjustDie:
                {
                    var face = (DiceFace)((int)set[t.Dice[0]] + t.Delta);
                    set.SetValue(t.Dice[0], face);
                    Log($"{t.Dice[0] + 1}. zar {(t.Delta > 0 ? "+1" : "-1")} → {DiceFaceInfo.Name(face, TargetDiceOwner.Hero.Dice)}");
                    AfterDiceChangedByCard();
                    break;
                }

                case CardEffectKind.CopyDie:
                    set.SetValue(t.Dice[0], set[t.Source]);
                    Log($"{t.Dice[0] + 1}. zar, {t.Source + 1}. zarla aynı oldu: {DiceFaceInfo.Name(set[t.Source], TargetDiceOwner.Hero.Dice)}");
                    AfterDiceChangedByCard();
                    break;

                case CardEffectKind.ForceReroll:
                {
                    var face = (DiceFace)Rng.Range(1, 7);
                    set.SetValue(t.Dice[0], face);
                    Log($"{TargetDiceOwner.Name} {t.Dice[0] + 1}. zarı yeniden attı: {DiceFaceInfo.Name(face, TargetDiceOwner.Hero.Dice)}");
                    AfterDiceChangedByCard();
                    break;
                }

                case CardEffectKind.RemoveOrBlockStatus when t.BlockIncoming:
                    if (t.Status == StatusType.Zehir) Pending.BlockPoison = true;
                    else Pending.BlockStun = true;
                    Log($"{self.Name}, {Pending.Ability.Name} saldırısının {StatusName(t.Status)} efektini engelledi.");
                    break;

                case CardEffectKind.RemoveStatus:
                case CardEffectKind.RemoveOrBlockStatus:
                {
                    var target = Players[t.Player];
                    target.ClearStatus(t.Status);
                    Log($"{target.Name} üzerindeki {StatusName(t.Status)} kaldırıldı.");
                    break;
                }

                case CardEffectKind.TransferStatus:
                {
                    var from = Players[t.Player];
                    var to = Players[1 - t.Player];
                    int n = from.Status(t.Status);
                    from.ClearStatus(t.Status);
                    to.AddStatus(t.Status, n);
                    Log($"{n} {StatusName(t.Status)}, {from.Name} oyuncusundan {to.Name} oyuncusuna geçti.");
                    break;
                }
            }
        }

        /// <summary>Saldırıya uğrayan oyuncu, bekleyen saldırının bu efektini engelleyebilir mi?</summary>
        public bool CanBlockIncoming(PlayerState p, StatusType s, out string reason)
        {
            reason = null;
            if (Pending == null || Pending.Fizzled || p != Opponent) { reason = "Sana verilmek üzere olan bir efekt yok."; return false; }
            if (!Pending.WillGive(s)) { reason = "Bu saldırı o efekti vermiyor."; return false; }
            return true;
        }

        public static string StatusName(StatusType s)
        {
            switch (s)
            {
                case StatusType.Zehir: return "Zehir";
                case StatusType.Sersemletme: return "Sersemletme";
                case StatusType.Koruma: return "Koruma";
                case StatusType.Ates: return "Ateş";
                case StatusType.BuyuCemberi: return "Büyü Çemberi";
                case StatusType.Kervan: return "Kervan";
                case StatusType.Su: return "Su";
                case StatusType.Kasirga: return "Kasırga";
                default: return "Kalkan";
            }
        }
    }
}
