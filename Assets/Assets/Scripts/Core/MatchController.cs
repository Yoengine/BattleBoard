using System;
using System.Collections.Generic;

namespace ZarDuello.Core
{
    public enum Phase
    {
        NotStarted,
        Income,     // gelir: zehir işler, kart çekilir
        Main1,      // kart oynama
        Roll,       // zar atma (5 zar, 3 atış)
        Attack,     // yetenek seçimi
        Defense,    // savunan oyuncu savunma zarı atar / kart oynar
        Main2,      // kart oynama
        GameOver
    }

    public static class PhaseInfo
    {
        public static string Name(Phase p)
        {
            switch (p)
            {
                case Phase.Income: return "Gelir";
                case Phase.Main1: return "Kart Oynama";
                case Phase.Roll: return "Zar Atma";
                case Phase.Attack: return "Saldırı";
                case Phase.Defense: return "Savunma";
                case Phase.Main2: return "Kart Oynama (2)";
                case Phase.GameOver: return "Oyun Bitti";
                default: return "-";
            }
        }
    }

    /// <summary>Savunmaya giden bekleyen saldırı.</summary>
    public sealed class PendingAttack
    {
        public AbilityDef Ability;
        public AbilityOutcome Outcome;
        public int ExtraBlock;      // savunma kartlarından gelen ek engel
    }

    /// <summary>
    /// Maçın kuralları ve tur akışı. Görsel katmandan bağımsızdır; HUD, zar tepsisi ve
    /// bilgisayar rakibi bu sınıfın metotlarını çağırır.
    /// </summary>
    public partial class MatchController
    {
        public const int DefenseDiceCount = 3;
        public const int BlockPerShieldFace = 2;
        public const int ReflectPerSwordFace = 1;

        public PlayerState[] Players { get; }
        public int ActiveIndex { get; private set; }
        public PlayerState Active => Players[ActiveIndex];
        public PlayerState Opponent => Players[1 - ActiveIndex];
        /// <summary>Şu an karar vermesi gereken oyuncu (savunmada savunan).</summary>
        public PlayerState Controller => Phase == Phase.Defense ? Opponent : Active;
        public Phase Phase { get; private set; } = Phase.NotStarted;
        public int TurnNumber { get; private set; }
        public DiceSet Dice { get; } = new DiceSet();
        public DiceSet DefenseDice { get; } = new DiceSet(DefenseDiceCount);
        public PendingAttack Pending { get; private set; }
        public PlayerState Winner { get; private set; }
        public IRandom Rng { get; }

        public event Action<Phase> PhaseChanged;
        public event Action<string> Logged;
        public event Action Changed;
        public event Action<PlayerState> GameEnded;
        /// <summary>Yetenek kullanıldı (saldıran, yetenek).</summary>
        public event Action<PlayerState, AbilityDef> AbilityUsed;
        /// <summary>Hasar gerçekleşti (hedef, miktar).</summary>
        public event Action<PlayerState, int> Damaged;
        public event Action<PlayerState, int> Healed;

        public MatchController(PlayerState p1, PlayerState p2, IRandom rng = null)
        {
            Players = new[] { p1, p2 };
            Rng = rng ?? new SystemRandom();
            foreach (var p in Players) p.Changed += RaiseChanged;
            Dice.Changed += RaiseChanged;
            DefenseDice.Changed += RaiseChanged;
        }

        public DiceResult CurrentResult => new DiceResult(Dice.Values);

        // ------------------------------------------------------------------ akış

        public void Start(int firstPlayer = 0)
        {
            if (Phase != Phase.NotStarted) return;
            ActiveIndex = firstPlayer;
            OnMatchStart();
            Log($"Maç başladı. {Active.Name} başlıyor.");
            StartTurn();
        }

        private void StartTurn()
        {
            TurnNumber++;
            SetPhase(Phase.Income);
            Log($"— Tur {TurnNumber}: {Active.Name} —");

            int poison = Active.Status(StatusType.Zehir);
            if (poison > 0)
            {
                int dealt = Active.TakeDamage(poison, ignoreShield: true);
                Active.AddStatus(StatusType.Zehir, -1);
                Log($"{Active.Name} zehirden {dealt} hasar aldı.");
                Damaged?.Invoke(Active, dealt);
                if (CheckGameOver()) return;
            }

            OnIncome(Active);
            SetPhase(Phase.Main1);
        }

        /// <summary>Kart oynama aşamasından zar aşamasına geçer.</summary>
        public bool GoToRoll()
        {
            if (Phase != Phase.Main1) return false;
            int rolls = DiceSet.DefaultRolls + Active.BonusRollsThisTurn;
            Active.BonusRollsThisTurn = 0;
            if (Active.Status(StatusType.Sersemletme) > 0)
            {
                rolls -= 1;
                Active.AddStatus(StatusType.Sersemletme, -1);
                Log($"{Active.Name} sersemlemiş: bu tur 1 atış hakkı eksik.");
            }
            Dice.ResetTurn(Math.Max(1, rolls));
            SetPhase(Phase.Roll);
            return true;
        }

        public bool ToggleHold(int index)
        {
            if (Phase != Phase.Roll) return false;
            return Dice.ToggleHold(index);
        }

        /// <summary>Atılacak zarların indeksleri; boşsa atış yapılamaz.</summary>
        public int[] BeginRoll()
        {
            if (Phase != Phase.Roll || !Dice.CanRoll) return Array.Empty<int>();
            return Dice.UnheldIndices();
        }

        /// <summary>Fiziksel (ya da RNG) zar sonucunu uygular.</summary>
        public bool CompleteRoll(int[] indices, DiceFace[] faces)
        {
            if (Phase != Phase.Roll) return false;
            if (!Dice.ApplyRoll(indices, faces)) return false;
            var r = CurrentResult;
            string combo = r.BestComboName == "-" ? "" : $" ({r.BestComboName})";
            Log($"{Active.Name} attı: {FacesText(Dice.Values)}{combo}. Kalan atış: {Dice.RollsLeft}");
            return true;
        }

        public bool RollWithRng()
        {
            var idx = BeginRoll();
            if (idx.Length == 0) return false;
            var faces = new DiceFace[idx.Length];
            for (int k = 0; k < idx.Length; k++) faces[k] = (DiceFace)Rng.Range(1, 7);
            return CompleteRoll(idx, faces);
        }

        public bool GoToAttack()
        {
            if (Phase != Phase.Roll || !Dice.HasRolled) return false;
            SetPhase(Phase.Attack);
            return true;
        }

        /// <summary>Aktif oyuncunun mevcut zarlarla kullanabileceği yeteneklerin indeksleri.</summary>
        public List<int> AvailableAbilities()
        {
            var list = new List<int>();
            if (!Dice.HasRolled) return list;
            var r = CurrentResult;
            var abilities = Active.Hero.Abilities;
            for (int i = 0; i < abilities.Count; i++) if (abilities[i].IsMet(r)) list.Add(i);
            return list;
        }

        public bool SelectAbility(int abilityIndex)
        {
            if (Phase != Phase.Attack) return false;
            if (!AvailableAbilities().Contains(abilityIndex)) return false;

            var ability = Active.Hero.Abilities[abilityIndex];
            var outcome = ability.Resolve(CurrentResult);
            if (outcome.Damage > 0)
            {
                outcome.Damage += Active.NextAttackBonus + Active.PermanentDamageBonus;
                Active.NextAttackBonus = 0;
            }
            Log($"{Active.Name} → {ability.Name}!");
            AbilityUsed?.Invoke(Active, ability);

            if (outcome.Heal > 0)
            {
                int h = Active.Heal(outcome.Heal);
                Log($"{Active.Name} {h} can kazandı.");
                Healed?.Invoke(Active, h);
            }
            if (outcome.Shield > 0)
            {
                Active.AddStatus(StatusType.Kalkan, outcome.Shield);
                Log($"{Active.Name} {outcome.Shield} Kalkan kazandı.");
            }

            if (!outcome.TargetsOpponent)
            {
                SetPhase(Phase.Main2);
                return true;
            }

            Pending = new PendingAttack { Ability = ability, Outcome = outcome };
            if (outcome.Unblockable)
            {
                Log("Saldırı savunulamaz!");
                ResolvePending(blocked: 0, reflected: 0);
                return true;
            }

            DefenseDice.ResetTurn(1);
            SetPhase(Phase.Defense);
            Log($"{Opponent.Name} savunuyor: {outcome.Damage} hasar geliyor.");
            return true;
        }

        public bool SkipAttack()
        {
            if (Phase != Phase.Attack) return false;
            Log($"{Active.Name} saldırmadı.");
            SetPhase(Phase.Main2);
            return true;
        }

        public int[] BeginDefenseRoll()
        {
            if (Phase != Phase.Defense || !DefenseDice.CanRoll) return Array.Empty<int>();
            return DefenseDice.UnheldIndices();
        }

        public bool CompleteDefenseRoll(int[] indices, DiceFace[] faces)
        {
            if (Phase != Phase.Defense) return false;
            if (!DefenseDice.ApplyRoll(indices, faces)) return false;
            var r = new DiceResult(DefenseDice.Values);
            int blocked = r.Count(DiceFace.Kalkan) * BlockPerShieldFace + Opponent.PermanentBlockBonus + Pending.ExtraBlock;
            int reflected = r.Count(DiceFace.Kilic) * ReflectPerSwordFace;
            Log($"{Opponent.Name} savunma zarı: {FacesText(DefenseDice.Values)} → {blocked} engel, {reflected} geri yansıtma.");
            ResolvePending(blocked, reflected);
            return true;
        }

        public bool DefenseRollWithRng()
        {
            var idx = BeginDefenseRoll();
            if (idx.Length == 0) return false;
            var faces = new DiceFace[idx.Length];
            for (int k = 0; k < idx.Length; k++) faces[k] = (DiceFace)Rng.Range(1, 7);
            return CompleteDefenseRoll(idx, faces);
        }

        private void ResolvePending(int blocked, int reflected)
        {
            var o = Pending.Outcome;
            var target = Opponent;

            int damage = Math.Max(0, o.Damage - blocked);
            if (damage > 0)
            {
                int dealt = target.TakeDamage(damage);
                Log($"{target.Name} {dealt} hasar aldı." + (dealt < damage ? $" ({damage - dealt} Kalkan emdi)" : ""));
                Damaged?.Invoke(target, dealt);
            }
            else if (o.Damage > 0) Log($"{target.Name} saldırının tamamını engelledi!");

            if (o.Poison > 0) { target.AddStatus(StatusType.Zehir, o.Poison); Log($"{target.Name} {o.Poison} Zehir aldı."); }
            if (o.Stun > 0) { target.AddStatus(StatusType.Sersemletme, o.Stun); Log($"{target.Name} sersemledi."); }

            if (reflected > 0)
            {
                int r = Active.TakeDamage(reflected);
                Log($"{Active.Name} {r} yansıyan hasar aldı.");
                Damaged?.Invoke(Active, r);
            }

            Pending = null;
            if (CheckGameOver()) return;
            SetPhase(Phase.Main2);
        }

        public bool EndTurn()
        {
            if (Phase != Phase.Main2) return false;
            OnTurnEnd(Active);
            ActiveIndex = 1 - ActiveIndex;
            StartTurn();
            return true;
        }

        // --------------------------------------------------------------- yardımcı

        private bool CheckGameOver()
        {
            if (Phase == Phase.GameOver) return true;
            PlayerState loser = null;
            foreach (var p in Players) if (p.IsDead) { loser = p; break; }
            if (loser == null) return false;

            bool bothDead = Players[0].IsDead && Players[1].IsDead;
            Winner = bothDead ? null : Players[1 - loser.Index];
            Pending = null;
            SetPhase(Phase.GameOver);
            Log(Winner == null ? "Berabere!" : $"{Winner.Name} kazandı!");
            GameEnded?.Invoke(Winner);
            return true;
        }

        /// <summary>Kartlarla verilen doğrudan hasar vb. sonrası maç bitişini kontrol eder.</summary>
        protected bool AfterDirectEffect() => CheckGameOver();

        private void SetPhase(Phase p)
        {
            Phase = p;
            OnPhaseChangedPartial(); // aşama değişince feda geri alma hakkı biter
            PhaseChanged?.Invoke(p);
            RaiseChanged();
        }

        protected void Log(string message) => Logged?.Invoke(message);
        protected void RaiseDamaged(PlayerState p, int amount) => Damaged?.Invoke(p, amount);
        protected void RaiseHealed(PlayerState p, int amount) => Healed?.Invoke(p, amount);
        private void RaiseChanged() => Changed?.Invoke();

        public static string FacesText(DiceFace[] faces) => string.Join(", ", Array.ConvertAll(faces, DiceFaceInfo.Name));

        // Kart sistemi bu kancaları doldurur.
        partial void OnMatchStartPartial();
        partial void OnIncomePartial(PlayerState player);
        partial void OnTurnEndPartial(PlayerState player);
        partial void OnPhaseChangedPartial();

        private void OnMatchStart() => OnMatchStartPartial();
        private void OnIncome(PlayerState p) => OnIncomePartial(p);
        private void OnTurnEnd(PlayerState p) => OnTurnEndPartial(p);
    }
}
