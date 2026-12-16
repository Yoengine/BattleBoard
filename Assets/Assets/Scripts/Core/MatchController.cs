using System;
using System.Collections.Generic;

namespace ZarDuello.Core
{
    /// <summary>
    /// Bir turun aşamaları, bu sırayla: Pre → Income → Main1 → Battle → Defence → Main2 → End.
    /// End'den sonra rakip aktif oyuncu olur ve onun turu Pre'den başlar.
    /// </summary>
    public enum Phase
    {
        NotStarted,
        Pre,        // tur başı efektleri (zehir vb.); yoksa hemen geçilir
        Income,     // aktif oyuncu el limitine kadar kart çeker
        Main1,      // kart oynama ve feda (Main 1 kartları)
        Battle,     // zar at → kart oyna → yetenek seç → tepki penceresi
        Defence,    // pasif savunma zarı atar → tepki penceresi → hasar
        Main2,      // kart oynama ve feda (Main 2 kartları)
        End,        // tur sonu efektleri; sonra sıra rakibe geçer
        GameOver
    }

    /// <summary>Battle aşamasının adımları.</summary>
    public enum BattleStep
    {
        Roll,       // a) zar atma, b) kart oynama
        Ability,    // c) yetenek seçimi
        Response    // d) tepki penceresi (bekleyen yetenek henüz uygulanmadı)
    }

    /// <summary>Defence aşamasının adımları.</summary>
    public enum DefenceStep
    {
        Roll,       // a) pasif savunma zarı atar
        Response,   // b) tepki penceresi
        LastCall    // c) son söz: pasife "savunma kartı oynayacak mısın?"; kapanınca savunma uygulanır
    }

    public static class PhaseInfo
    {
        public static string Name(Phase p)
        {
            switch (p)
            {
                case Phase.Pre: return "Ön Faz";
                case Phase.Income: return "Açılış Fazı";
                case Phase.Main1: return "1. Ana Faz";
                case Phase.Battle: return "Saldırı Fazı";
                case Phase.Defence: return "Savunma Fazı";
                case Phase.Main2: return "2. Ana Faz";
                case Phase.End: return "Son Faz";
                case Phase.GameOver: return "Oyun Bitti";
                default: return "-";
            }
        }

        /// <summary>Arayüzde gösterilen tur sırası.</summary>
        public static readonly Phase[] TurnOrder =
            { Phase.Pre, Phase.Income, Phase.Main1, Phase.Battle, Phase.Defence, Phase.Main2, Phase.End };
    }

    /// <summary>Seçilmiş ama henüz uygulanmamış yetenek (Battle'da) ya da savunmaya giden saldırı (Defence'ta).</summary>
    public sealed class PendingAttack
    {
        public AbilityDef Ability;
        public AbilityOutcome Outcome;
        public int BonusDamage;     // kartlardan ve geliştirmelerden gelen ek hasar
        public bool Fizzled;        // zarlar değişti, yeteneğin şartı artık sağlanmıyor
        public int ExtraBlock;      // savunma kartlarından gelen ek engel
        public bool DefenceRolled;  // savunma zarı atıldı mı
        public int DiceBlock;       // savunma zarlarındaki Kalkanlardan gelen engel
        public int Reflect;         // savunma zarlarındaki Kılıçlardan gelen yansıtma
        public int DefenceHeal;     // kahramana özel savunmadan gelen can
        public bool BlockPoison;    // Koruyucu Muska: bu saldırının Zehiri verilmez
        public bool BlockStun;      // Koruyucu Muska: bu saldırının Sersemletmesi verilmez
        public bool FireUsed;       // Ateş tokeni harcandı (hasar 6 ve üstüyse savunma zarı atılamaz)
        public bool ProtectionUsed; // Koruma tokeni: hasarın yarısı engellenir
        public int DefenceDraw;     // kahramana özel savunmadan gelen kart çekme
        public StatusType? TokenPick; // seçimli token ödülünde seçilen token

        /// <summary>Bu saldırı rakibe şu efekti verecek mi (engellenmemişse)?</summary>
        public bool WillGive(StatusType s) =>
            s == StatusType.Zehir ? Outcome.Poison > 0 && !BlockPoison
            : s == StatusType.Sersemletme && Outcome.Stun > 0 && !BlockStun;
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
        /// <summary>Sırası gelen oyuncu.</summary>
        public PlayerState Active => Players[ActiveIndex];
        /// <summary>Pasif oyuncu (sırası gelmeyen).</summary>
        public PlayerState Opponent => Players[1 - ActiveIndex];
        public Phase Phase { get; private set; } = Phase.NotStarted;
        public BattleStep BattleStep { get; private set; }
        public DefenceStep DefenceStep { get; private set; }
        /// <summary>Açık tepki penceresi; yoksa null.</summary>
        public ResponseWindow Window { get; private set; }
        public int TurnNumber { get; private set; }
        /// <summary>Bu turda başlatılan ek atak sayısı (ör. "tekrar atak fazı başlar" yetenekleri).</summary>
        public int ExtraAttacksThisTurn { get; private set; }
        public DiceSet Dice { get; } = new DiceSet();
        /// <summary>Savunma zarları; sayısı savunan kahramana göre değişir (varsayılan 3).</summary>
        public DiceSet DefenseDice { get; private set; } = new DiceSet(DefenseDiceCount);
        public PendingAttack Pending { get; private set; }
        public PlayerState Winner { get; private set; }
        public IRandom Rng { get; }

        /// <summary>
        /// Şu an karar vermesi gereken oyuncu: tepki penceresinde söz sahibi,
        /// savunma zarında pasif oyuncu, diğer her durumda aktif oyuncu.
        /// </summary>
        public PlayerState Controller
        {
            get
            {
                if (Window != null) return Players[Window.Holder];
                if (Phase == Phase.Defence) return Opponent;
                return Active;
            }
        }

        public bool InResponse => Window != null;

        public event Action<Phase> PhaseChanged;
        public event Action<string> Logged;
        public event Action Changed;
        public event Action<PlayerState> GameEnded;
        /// <summary>Yetenek uygulandı (saldıran, yetenek).</summary>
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

        public DiceResult CurrentResult => new DiceResult(Dice.Values, Active.Hero?.Dice);

        // ------------------------------------------------------- tur başı / sonu

        public void Start(int firstPlayer = 0)
        {
            if (Phase != Phase.NotStarted) return;
            ActiveIndex = firstPlayer;
            OnMatchStart();
            Log($"Maç başladı. {Active.Name} başlıyor.");
            StartTurn();
        }

        /// <summary>Pre ve Income oyuncu kararı gerektirmez: hemen uygulanıp Main 1'e geçilir.</summary>
        private void StartTurn()
        {
            TurnNumber++;
            ExtraAttacksThisTurn = 0;
            Log($"— Tur {TurnNumber}: {Active.Name} —");

            SetPhase(Phase.Pre);
            ApplyPreEffects();
            ApplyWater();
            if (CheckGameOver()) return;

            SetPhase(Phase.Income);
            OnIncome(Active);

            SetPhase(Phase.Main1);
        }

        /// <summary>Pre: tur başında tetiklenen efektler. Şimdilik yalnızca zehir.</summary>
        private void ApplyPreEffects()
        {
            int poison = Active.Status(StatusType.Zehir);
            if (poison > 0)
            {
                int dealt = Active.TakeDamage(poison, ignoreShield: true);
                Active.AddStatus(StatusType.Zehir, -1);
                Log($"{Active.Name} zehirden {dealt} hasar aldı.");
                Damaged?.Invoke(Active, dealt);
            }
        }

        /// <summary>
        /// Main 2'den çıkış: End efektleri uygulanır, el sınırını aşan kartlar atılır ve sıra rakibe geçer.
        /// discard: atılacak kartların eldeki sıraları (verilmezse elin sonundakiler atılır).
        /// </summary>
        public bool EndTurn(System.Collections.Generic.IList<int> discard = null)
        {
            if (Phase != Phase.Main2) return false;
            SetPhase(Phase.End);
            OnTurnEnd(Active);
            DiscardDownToLimit(Active, discard);
            if (CheckGameOver()) return true;
            ActiveIndex = 1 - ActiveIndex;
            StartTurn();
            return true;
        }

        // ------------------------------------------------------------- Battle

        /// <summary>Main 1'den Battle'a geçer (zar atma adımı).</summary>
        public bool GoToBattle()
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
            BattleStep = BattleStep.Roll;
            SetPhase(Phase.Battle);
            return true;
        }

        private bool InBattleRoll => Phase == Phase.Battle && BattleStep == BattleStep.Roll;

        public bool ToggleHold(int index)
        {
            if (!InBattleRoll) return false;
            return Dice.ToggleHold(index);
        }

        /// <summary>Atılacak zarların indeksleri; boşsa atış yapılamaz.</summary>
        public int[] BeginRoll()
        {
            if (!InBattleRoll || !Dice.CanRoll) return Array.Empty<int>();
            return Dice.UnheldIndices();
        }

        /// <summary>Fiziksel (ya da RNG) zar sonucunu uygular.</summary>
        public bool CompleteRoll(int[] indices, DiceFace[] faces)
        {
            if (!InBattleRoll) return false;
            if (!Dice.ApplyRoll(indices, faces)) return false;
            var r = CurrentResult;
            string combo = r.BestComboName == "-" ? "" : $" ({r.BestComboName})";
            Log($"{Active.Name} attı: {FacesText(Dice.Values, Active.Hero.Dice)}{combo}. Kalan atış: {Dice.RollsLeft}");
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

        /// <summary>Zar atmayı bitirir, yetenek seçimine geçer.</summary>
        public bool GoToAttack()
        {
            if (!InBattleRoll || !Dice.HasRolled) return false;
            BattleStep = BattleStep.Ability;
            RaisePhaseStepChanged();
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

        /// <summary>
        /// Yetenek seçilir ama uygulanmaz: "bekleyen yetenek" olur ve tepki penceresi açılır
        /// (söz pasif oyuncudan başlar). options: harcanacak tokenler ve seçimli token ödülü.
        /// </summary>
        public bool SelectAbility(int abilityIndex, AbilityOptions options = null)
        {
            if (Phase != Phase.Battle || BattleStep != BattleStep.Ability) return false;
            if (!AvailableAbilities().Contains(abilityIndex)) return false;

            var ability = Active.Hero.Abilities[abilityIndex];
            var outcome = ability.Resolve(CurrentResult);
            int bonus = 0;
            if (outcome.Damage > 0)
            {
                bonus = Active.NextAttackBonus + Active.PermanentDamageBonus;
                outcome.Damage += bonus;
                Active.NextAttackBonus = 0;
            }
            Pending = new PendingAttack { Ability = ability, Outcome = outcome, BonusDamage = bonus };
            if (outcome.TokenChoice != null)
            {
                var pick = options?.TokenPick;
                Pending.TokenPick = pick.HasValue && Array.IndexOf(outcome.TokenChoice, pick.Value) >= 0 ? pick : outcome.TokenChoice[0];
            }
            Log($"{Active.Name} yeteneğini seçti: {ability.Name}.");
            ApplyAttackTokens(Pending, options);

            BattleStep = BattleStep.Response;
            OpenWindow(ResponseKind.Battle);
            return true;
        }

        /// <summary>Yetenek seçmeden Battle'ı bitirir (Defence atlanır).</summary>
        public bool SkipAttack()
        {
            if (Phase != Phase.Battle || BattleStep != BattleStep.Ability) return false;
            Log($"{Active.Name} yetenek kullanmadı.");
            FinishAttack(false);
            return true;
        }

        /// <summary>Battle tepki penceresi kapandı: bekleyen yetenek uygulanır.</summary>
        private void ApplyPendingAbility()
        {
            var ability = Pending.Ability;
            // Tepkide engellenen efektler verilmez.
            if (Pending.BlockPoison) Pending.Outcome.Poison = 0;
            if (Pending.BlockStun) Pending.Outcome.Stun = 0;
            var outcome = Pending.Outcome;
            if (Pending.Fizzled)
            {
                // Tepki sırasında zarlar değişti ve yeteneğin şartı artık sağlanmıyor.
                Log($"{ability.Name} boşa gitti: zarlar artık şartı sağlamıyor.");
                Pending = null;
                FinishAttack(false);
                return;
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
            if (outcome.RemoveOwnStatus) RemoveWorstStatus(Active);
            outcome = ApplyAbilityRewards(outcome);
            if (outcome.ExtraAttackRollDice > 0)
            {
                // Ör. Savaş Borusu: zarlar atılır, şart sağlanırsa saldırıdan sonra yeni atak başlar.
                var faces = new DiceFace[outcome.ExtraAttackRollDice];
                for (int i = 0; i < faces.Length; i++) faces[i] = (DiceFace)Rng.Range(1, 7);
                bool ok = outcome.ExtraAttackCheck == null || outcome.ExtraAttackCheck(faces);
                Log($"{ability.Name}: {FacesText(faces, Active.Hero.Dice)} → " + (ok ? "yeniden atak kazanıldı!" : "yeniden atak yok."));
                if (ok) { outcome.ExtraAttack = true; Pending.Outcome = outcome; }
            }

            // Rakibi hedeflemeyen yetenek: Defence atlanır.
            if (!outcome.TargetsOpponent)
            {
                Pending = null;
                FinishAttack(outcome.ExtraAttack);
                return;
            }

            // Savunulamaz yetenek: savunma zarı atılmaz, hasar doğrudan uygulanır.
            if (outcome.Unblockable)
            {
                Log("Saldırı savunulamaz!");
                ResolvePending(blocked: 0, reflected: 0);
                return;
            }

            // Savunma zarı atılamaz: Defence doğrudan tepki penceresiyle başlar (savunma kartı oynanabilir).
            if (outcome.NoDefenceRoll)
            {
                DefenceStep = DefenceStep.Response;
                SetPhase(Phase.Defence);
                Log($"{Opponent.Name} savunma zarı atamaz: {outcome.Damage} hasar geliyor (savunma kartı oynanabilir).");
                OpenWindow(ResponseKind.Defence);
                return;
            }

            int count = Opponent.Hero?.Defence?.DiceCount ?? DefenseDiceCount;
            if (DefenseDice.Count != count)
            {
                DefenseDice.Changed -= RaiseChanged;
                DefenseDice = new DiceSet(count);
                DefenseDice.Changed += RaiseChanged;
            }
            DefenseDice.ResetTurn(1);
            DefenceStep = DefenceStep.Roll;
            SetPhase(Phase.Defence);
            Log($"{Opponent.Name} savunuyor: {outcome.Damage} hasar geliyor.");
        }

        // ------------------------------------------------------------ Defence

        public int[] BeginDefenseRoll()
        {
            if (Phase != Phase.Defence || DefenceStep != DefenceStep.Roll || !DefenseDice.CanRoll) return Array.Empty<int>();
            return DefenseDice.UnheldIndices();
        }

        /// <summary>Savunma zarı atıldı: sonuç saklanır, tepki penceresi açılır (söz aktiften başlar).</summary>
        public bool CompleteDefenseRoll(int[] indices, DiceFace[] faces)
        {
            if (Phase != Phase.Defence || DefenceStep != DefenceStep.Roll) return false;
            if (!DefenseDice.ApplyRoll(indices, faces)) return false;
            Pending.DefenceRolled = true;
            ScoreDefenceDice();
            Log($"{Opponent.Name} savunma zarı: {FacesText(DefenseDice.Values, Opponent.Hero.Dice)} → {Pending.DiceBlock} engel, {Pending.Reflect} geri yansıtma"
                + (Pending.DefenceHeal > 0 ? $", {Pending.DefenceHeal} can" : "")
                + (Pending.DefenceDraw > 0 ? $", {Pending.DefenceDraw} kart." : "."));

            DefenceStep = DefenceStep.Response;
            OpenWindow(ResponseKind.Defence);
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

        /// <summary>Savunma zarlarından engel ve yansıtmayı hesaplar.</summary>
        private void ScoreDefenceDice()
        {
            var o = ScoreDefence(Opponent.Hero, DefenseDice.Values);
            Pending.DiceBlock = o.Block;
            Pending.Reflect = o.Reflect;
            Pending.DefenceHeal = o.Heal;
            Pending.DefenceDraw = o.Draw;
        }

        /// <summary>
        /// Savunma zarlarının sonucu: kahramanın kendi savunma yeteneği varsa o,
        /// yoksa her Kalkan 2 engel, her Kılıç 1 yansıtma.
        /// </summary>
        public static DefenceOutcome ScoreDefence(HeroDef hero, IReadOnlyList<DiceFace> faces)
        {
            var r = new DiceResult(faces, hero?.Dice);
            if (hero?.Defence != null) return hero.Defence.Resolve(r);
            return new DefenceOutcome
            {
                Block = r.Count(DiceFace.Kalkan) * BlockPerShieldFace,
                Reflect = r.Count(DiceFace.Kilic) * ReflectPerSwordFace,
            };
        }

        /// <summary>Oyuncunun üzerindeki en ağır olumsuz efekti (Zehir ya da Sersemletme) kaldırır.</summary>
        private void RemoveWorstStatus(PlayerState p)
        {
            int z = p.Status(StatusType.Zehir), s = p.Status(StatusType.Sersemletme);
            if (z == 0 && s == 0) return;
            var st = z >= s ? StatusType.Zehir : StatusType.Sersemletme;
            p.ClearStatus(st);
            Log($"{p.Name} üzerindeki {StatusName(st)} kaldırıldı.");
        }

        /// <summary>
        /// Kartlarla zar değiştirildikten sonra: bekleyen yetenek yeni zarlarla yeniden hesaplanır
        /// (şart sağlanmıyorsa boşa gider), Defence'ta engel ve yansıtma yeniden hesaplanır.
        /// </summary>
        private void AfterDiceChangedByCard()
        {
            if (Phase == Phase.Battle && Pending != null)
            {
                var r = CurrentResult;
                bool met = Pending.Ability.IsMet(r);
                if (!met && !Pending.Fizzled) Log($"Zarlar değişti: {Pending.Ability.Name} artık kullanılamıyor.");
                Pending.Fizzled = !met;
                if (met)
                {
                    var o = Pending.Ability.Resolve(r);
                    if (o.Damage > 0) o.Damage += Pending.BonusDamage;
                    if (Pending.FireUsed && FireApplies(o.Damage)) o.NoDefenceRoll = true;
                    Pending.Outcome = o;
                }
            }
            else if (Phase == Phase.Defence && Pending != null && Pending.DefenceRolled)
                ScoreDefenceDice();
            DiceChangedByCard?.Invoke();
            RaiseChanged();
        }

        /// <summary>Kartla zar değişti (görsel zarlar güncellensin).</summary>
        public event Action DiceChangedByCard;

        /// <summary>Savunmanın toplam engeli: zar + kalıcı geliştirme + savunma kartları.</summary>
        public int TotalBlock => Pending == null ? 0 : Pending.DiceBlock + Opponent.PermanentBlockBonus + Pending.ExtraBlock + ProtectionBlock;

        private void ResolvePending(int blocked, int reflected)
        {
            var o = Pending.Outcome;
            var target = Opponent;

            // Kahramana özel savunmadan gelen can, hasardan önce eklenir.
            if (Pending.DefenceHeal > 0)
            {
                int h = target.Heal(Pending.DefenceHeal);
                Log($"{target.Name} savunmada {h} can kazandı.");
                Healed?.Invoke(target, h);
            }
            if (Pending.DefenceDraw > 0) Draw(target, Pending.DefenceDraw);

            int damage = Math.Max(0, o.Damage - blocked);
            if (damage > 0)
            {
                int dealt = target.TakeDamage(damage);
                Log($"{target.Name} {dealt} hasar aldı." + (dealt < damage ? $" ({damage - dealt} Kalkan emdi)" : ""));
                Damaged?.Invoke(target, dealt);
            }
            else if (o.Damage > 0) Log($"{target.Name} saldırının tamamını engelledi!");

            if (o.Poison > 0 && !Pending.BlockPoison) { target.AddStatus(StatusType.Zehir, o.Poison); Log($"{target.Name} {o.Poison} Zehir aldı."); }
            if (o.Stun > 0 && !Pending.BlockStun) { target.AddStatus(StatusType.Sersemletme, o.Stun); Log($"{target.Name} sersemledi."); }
            if (o.Kasirga > 0) { target.AddStatus(StatusType.Kasirga, o.Kasirga); Log($"{target.Name} {o.Kasirga} Kasırga aldı."); }

            if (reflected > 0)
            {
                int r = Active.TakeDamage(reflected);
                Log($"{Active.Name} {r} yansıyan hasar aldı.");
                Damaged?.Invoke(Active, r);
            }

            bool extra = o.ExtraAttack;
            Pending = null;
            if (CheckGameOver()) return;
            FinishAttack(extra);
        }

        /// <summary>
        /// Saldırı bitti: yetenek ek atak veriyorsa (ve bu turun hakkı dolmadıysa) yeni bir
        /// Battle zar atma adımı başlar, yoksa Main 2'ye geçilir.
        /// </summary>
        private void FinishAttack(bool extraAttack)
        {
            // Ek atak sınırsız (kullanıcı kararı): her ek atakta zarlar baştan atılır.
            if (extraAttack)
            {
                ExtraAttacksThisTurn++;
                Log($"{Active.Name} yeniden saldırıyor: yeni atak fazı!");
                Dice.ResetTurn(DiceSet.DefaultRolls);
                BattleStep = BattleStep.Roll;
                SetPhase(Phase.Battle);
                return;
            }
            SetPhase(Phase.Main2);
        }

        // ------------------------------------------------------- tepki penceresi

        private void OpenWindow(ResponseKind kind)
        {
            Window = new ResponseWindow(kind, ActiveIndex);
            Window.PriorityChanged += i => Log($"Söz sırası: {Players[i].Name} (kart oynamak istiyor mu?)");
            Log($"Tepki penceresi açıldı. Söz sırası: {Players[Window.Holder].Name}.");
            RaisePhaseStepChanged();
        }

        /// <summary>Söz sahibi kart oynamıyor ("pas").</summary>
        public bool Pass(PlayerState p)
        {
            if (Window == null || p.Index != Window.Holder) return false;
            Log($"{p.Name} pas geçti.");
            Window.Pass(p.Index);
            if (!Window.IsOpen) CloseWindow();
            else RaisePhaseStepChanged();
            return true;
        }

        /// <summary>Kart oynandıktan sonra söz karşı tarafa geçer.</summary>
        private void OnResponseCardPlayed(PlayerState p)
        {
            if (Window == null || p.Index != Window.Holder || Phase == Phase.GameOver) return;
            Window.Play(p.Index);
            RaisePhaseStepChanged();
        }

        private void CloseWindow()
        {
            var kind = Window.Kind;
            Window = null;
            if (kind == ResponseKind.Battle)
            {
                Log("Tepki penceresi kapandı, yetenek uygulanıyor.");
                ApplyPendingAbility();
            }
            else if (kind == ResponseKind.Defence)
            {
                // Defence sonu: pasif oyuncuya son kez savunma kartı sorulur.
                Log("Tepki penceresi kapandı.");
                DefenceStep = DefenceStep.LastCall;
                Window = new ResponseWindow(ResponseKind.LastDefence, ActiveIndex);
                Log($"Savunma sonu: {Opponent.Name}, savunma kartı oynayacak mısın?");
                RaisePhaseStepChanged();
            }
            else
            {
                Log("Savunma uygulanıyor.");
                ResolvePending(TotalBlock, Pending.Reflect);
            }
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
            Window = null;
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
            OnPhaseChangedPartial(true); // aşama değişti: feda geri alma biter, artan enerji yok olur
            PhaseChanged?.Invoke(p);
            RaiseChanged();
        }

        /// <summary>Aşama içindeki adım ya da söz sahibi değişti (feda geri alma hakkı da biter).</summary>
        private void RaisePhaseStepChanged()
        {
            OnPhaseChangedPartial(false);
            RaiseChanged();
        }

        protected void Log(string message) => Logged?.Invoke(message);
        protected void RaiseDamaged(PlayerState p, int amount) => Damaged?.Invoke(p, amount);
        protected void RaiseHealed(PlayerState p, int amount) => Healed?.Invoke(p, amount);
        private void RaiseChanged() => Changed?.Invoke();

        public static string FacesText(DiceFace[] faces, HeroDice dice = null) =>
            string.Join(", ", Array.ConvertAll(faces, f => DiceFaceInfo.Name(f, dice)));

        // Kart sistemi bu kancaları doldurur.
        partial void OnMatchStartPartial();
        partial void OnIncomePartial(PlayerState player);
        partial void OnTurnEndPartial(PlayerState player);
        partial void OnPhaseChangedPartial(bool phaseChanged);

        private void OnMatchStart() => OnMatchStartPartial();
        private void OnIncome(PlayerState p) => OnIncomePartial(p);
        private void OnTurnEnd(PlayerState p) => OnTurnEndPartial(p);
    }
}
