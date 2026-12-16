using UnityEngine;
using UnityEngine.SceneManagement;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>
    /// Maç mantığını (MatchController) masa sahnesine ve HUD'a bağlar.
    /// Hem oyuncu düğmeleri hem bilgisayar rakibi aynı Do* metotlarını kullanır.
    /// </summary>
    public sealed class GameDirector : MonoBehaviour
    {
        public MatchController Match { get; private set; }
        public DiceTray Tray { get; private set; }
        public bool Busy => Tray.Busy || _hud.OverlayOpen;

        private GameAssets _assets;
        private HudView _hud;
        private HandView _hand;
        private PlayerPanelView[] _panels;
        private CardPileView[] _decks, _discards;
        private AudioSource _audio;
        private bool _dirty = true;
        private PlayerState _lastController;
        private IComputerPlayer _ai;

        public void Init(GameAssets assets, DiceTray tray)
        {
            _assets = assets;
            Tray = tray;
            _audio = gameObject.AddComponent<AudioSource>();

            // Kahramanlar seçim ekranından GameSession üzerinden gelir.
            var p1 = new PlayerState(0, GameSession.Player1Name, GameSession.Player1Hero ?? HeroDatabase.SinirBekcisi);
            var p2 = new PlayerState(1, GameSession.Mode == GameMode.VsComputer ? "Bilgisayar" : GameSession.Player2Name,
                GameSession.Player2Hero ?? HeroDatabase.SinirBekcisi);
            Match = new MatchController(p1, p2);
            if (GameSession.Mode == GameMode.VsComputer) _ai = ComputerPlayerFactory.Create(this, p2);

            BuildUi();

            Match.Changed += () => _dirty = true;
            Match.Logged += _hud.AddLog;
            Match.Damaged += OnDamaged;
            Match.Healed += (p, n) => { if (n > 0) _hud.Toast($"{p.Name} +{n} can", new Color(0.5f, 1f, 0.5f)); };
            Match.AbilityUsed += (p, a) => _hud.Toast($"{p.Name}: {a.Name}!", Ui.Gold);
            Match.CardPlayed += (p, c) => Play(_assets.cardPlace);
            Match.CardSacrificed += (p, c) => Play(_assets.chips);
            Match.SacrificeUndone += (p, c) => Play(_assets.cardSlide);
            Match.CardDrawn += (p, c) => Play(_assets.cardSlide);
            Match.GameEnded += OnGameEnded;
            Tray.DieClicked += OnDieClicked;

            Match.Start();
        }

        private void BuildUi()
        {
            var canvas = Ui.CreateCanvas("HUD");
            var table = Tray.transform.parent;
            var cam = Camera.main;
            _panels = new PlayerPanelView[2];
            _decks = new CardPileView[2];
            _discards = new CardPileView[2];
            for (int i = 0; i < 2; i++)
            {
                int idx = i;
                // Oyuncu panosu masanın üzerinde (yakın yarı 1. oyuncu, karşı yarı 2. oyuncu).
                var board = BoardLayout.BuildBoard(table, _assets, i, cam);
                _panels[i] = new PlayerPanelView(board, _assets, Match.Players[i]);
                _panels[i].Root.Stretch();
                _decks[i] = new CardPileView(table, _assets, BoardLayout.PileCenter(i, 0), "Deste", false, cam);
                _discards[i] = new CardPileView(table, _assets, BoardLayout.PileCenter(i, 1), "Atılan", true, cam);
                _panels[i].AbilityClicked += a => { if (IsHumanTurn(Match.Players[idx])) DoSelectAbility(a); };
            }

            _hand = new HandView(canvas.transform, _assets);
            _hand.PlayClicked += i => { if (IsHumanControl()) DoPlayCard(HandOwner.Index, i); };
            _hand.SacrificeClicked += i => { if (IsHumanControl()) DoSacrifice(HandOwner.Index, i); };
            _hand.UndoClicked += () => { if (IsHumanControl()) DoUndoSacrifice(HandOwner.Index); };

            _hud = new HudView(canvas.transform);
            _hud.Primary.onClick.AddListener(OnPrimary);
            _hud.Secondary.onClick.AddListener(OnSecondary);
            _hud.MenuButton.onClick.AddListener(() =>
            {
                if (_hud.OverlayOpen) return;
                _hud.ShowOverlay("Ana menüye dön?", "Bu maç kaybolacak.", "Evet",
                    () => SceneManager.LoadScene(GameSession.MenuScene), "Hayır", () => { _hud.HideOverlay(); _dirty = true; });
            });
        }

        // ------------------------------------------------------------ yardımcılar

        public bool IsAi(PlayerState p) => _ai != null && p == _ai.Player;
        private bool IsHumanControl() => !IsAi(Match.Controller) && !Busy;
        private bool IsHumanTurn(PlayerState p) => p == Match.Active && IsHumanControl();
        /// <summary>Elinin gösterileceği oyuncu: bilgisayara karşı hep insan, hotseat'te karar veren.</summary>
        private PlayerState HandOwner => _ai != null ? Match.Players[1 - _ai.Player.Index] : Match.Controller;

        private static int SideOf(PlayerState p) => p.Index == 0 ? +1 : -1;

        private void Play(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return;
            _audio.PlayOneShot(clips[Random.Range(0, clips.Length)], 0.8f);
        }

        // ------------------------------------------------------------- eylemler

        public bool DoGoToRoll()
        {
            if (Busy || !Match.GoToRoll()) return false;
            Tray.SetActiveCount(DiceSet.DefaultDiceCount);
            Tray.ClearHeld();
            Tray.ArrangeImmediate();
            return true;
        }

        public bool DoRoll()
        {
            if (Busy) return false;
            var idx = Match.BeginRoll();
            if (idx.Length == 0) return false;
            Tray.Roll(idx, SideOf(Match.Active), (i, f) => Match.CompleteRoll(i, f));
            _dirty = true;
            return true;
        }

        public bool DoToggleHold(int die)
        {
            if (Busy || !Match.ToggleHold(die)) return false;
            Tray.SetHeld(die, Match.Dice.IsHeld(die));
            Play(_assets.chips);
            return true;
        }

        public bool DoGoToAttack() => !Busy && Match.GoToAttack();
        public bool DoSelectAbility(int i) => !Busy && Match.SelectAbility(i);
        public bool DoSkipAttack() => !Busy && Match.SkipAttack();

        public bool DoDefenseRoll()
        {
            if (Busy) return false;
            var idx = Match.BeginDefenseRoll();
            if (idx.Length == 0) return false;
            Tray.SetActiveCount(MatchController.DefenseDiceCount);
            Tray.ClearHeld();
            Tray.Roll(idx, SideOf(Match.Opponent), (i, f) => Match.CompleteDefenseRoll(i, f));
            _dirty = true;
            return true;
        }

        public bool DoEndTurn() => !Busy && Match.EndTurn();

        public bool DoPlayCard(int playerIndex, int handIndex)
        {
            if (Busy) return false;
            var p = Match.Players[playerIndex];
            if (handIndex < 0 || handIndex >= p.Hand.Count) return false;
            var card = p.Hand[handIndex];
            if (!Match.CanPlay(p, card, out var reason)) { _hud.Toast(reason, new Color(1f, 0.6f, 0.5f)); return false; }
            return Match.PlayCard(p, handIndex);
        }

        public bool DoSacrifice(int playerIndex, int handIndex) => !Busy && Match.SacrificeCard(Match.Players[playerIndex], handIndex);
        public bool DoUndoSacrifice(int playerIndex) => !Busy && Match.UndoSacrifice(Match.Players[playerIndex]);

        // ----------------------------------------------------------- girdiler

        private void OnDieClicked(int die)
        {
            if (Match.Phase == Phase.Roll && IsHumanControl()) DoToggleHold(die);
        }

        private void OnPrimary()
        {
            if (!IsHumanControl()) return;
            switch (Match.Phase)
            {
                case Phase.Main1: DoGoToRoll(); break;
                case Phase.Roll: DoRoll(); break;
                case Phase.Attack: DoSkipAttack(); break;
                case Phase.Defense: DoDefenseRoll(); break;
                case Phase.Main2: DoEndTurn(); break;
            }
        }

        private void OnSecondary()
        {
            if (!IsHumanControl()) return;
            if (Match.Phase == Phase.Roll) DoGoToAttack();
        }

        private void OnDamaged(PlayerState p, int amount)
        {
            if (amount <= 0) return;
            _panels[p.Index].FlashDamage();
            _hud.Toast($"{p.Name} -{amount}", new Color(1f, 0.4f, 0.4f));
            Play(_assets.chips);
        }

        private void OnGameEnded(PlayerState winner)
        {
            _dirty = true;
            string title = winner == null ? "Berabere!" : $"{winner.Name} kazandı!";
            _hud.ShowOverlay(title, $"{Match.TurnNumber} tur sürdü.", "Yeniden Oyna",
                () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex),
                "Ana Menü", () => SceneManager.LoadScene(GameSession.MenuScene));
        }

        // ------------------------------------------------------------- döngü

        private void Update()
        {
            float dt = Time.deltaTime;
            _hud.Tick(dt);
            foreach (var p in _panels) p.Tick(dt);

            if (Match.Phase != Phase.GameOver && _ai != null && IsAi(Match.Controller) && !Busy)
                _ai.Tick(dt);
        }

        private void LateUpdate()
        {
            CheckHandover();
            // Devir ekranı açıkken el gizli kalsın (hotseat'te rakip görmesin).
            _hand.Root.gameObject.SetActive(!_hud.OverlayOpen || Match.Phase == Phase.GameOver);
            if (!_dirty) return;
            _dirty = false;
            Refresh();
        }

        /// <summary>Hotseat'te karar veren oyuncu değişince eli gizleyen devir ekranı.</summary>
        private void CheckHandover()
        {
            var c = Match.Controller;
            if (c == _lastController || Match.Phase == Phase.GameOver) return;
            bool first = _lastController == null;
            _lastController = c;
            if (_ai != null || first && GameSession.Mode != GameMode.Hotseat) return;
            string why = Match.Phase == Phase.Defense ? "Savunma sırası" : "Sıra";
            _hud.ShowOverlay($"{why}: {c.Name}", "Kartlarını rakibin görmesin.\nHazır olunca devam et.", "Hazırım",
                () => { _hud.HideOverlay(); _dirty = true; });
        }

        private void Refresh()
        {
            var m = Match;
            for (int i = 0; i < 2; i++)
            {
                var p = m.Players[i];
                _panels[i].Refresh(m, p);
                _decks[i].Set(p.Deck.Count, null);
                _discards[i].Set(p.Discard.Count, p.Discard.Count > 0 ? p.Discard[p.Discard.Count - 1] : null);
            }
            _hand.Refresh(m, HandOwner);
            _hud.SetPhase(m.Phase);

            var a = m.Active;
            bool ai = IsAi(m.Controller) && m.Phase != Phase.GameOver;
            string who = m.Phase == Phase.Defense ? m.Opponent.Name : a.Name;
            _hud.SetBanner($"Tur {m.TurnNumber} — {who} — {PhaseInfo.Name(m.Phase)}", Hint(m, ai));

            if (m.Dice.HasRolled && (m.Phase == Phase.Roll || m.Phase == Phase.Attack))
            {
                var r = m.CurrentResult;
                _hud.SetCombo($"Zarlar: {MatchController.FacesText(m.Dice.Values)}\nEn iyi: {r.BestComboName}");
            }
            else if (m.Phase == Phase.Defense && m.Pending != null)
                _hud.SetCombo($"Gelen saldırı: {m.Pending.Ability.Name}\n{m.Pending.Outcome.Damage} hasar (+{m.Pending.ExtraBlock} engel)");
            else _hud.SetCombo("");

            if (ai) { _hud.SetButtons("Bilgisayar düşünüyor…", false, null, false); return; }
            bool free = !Tray.Busy;
            switch (m.Phase)
            {
                case Phase.Main1: _hud.SetButtons("Zar Aşamasına Geç", free, null, false); break;
                case Phase.Roll:
                    _hud.SetButtons($"Zar At ({m.Dice.RollsLeft} hak)", free && m.Dice.CanRoll,
                        "Saldırıya Geç", free && m.Dice.HasRolled);
                    break;
                case Phase.Attack: _hud.SetButtons("Saldırma (pas geç)", free, null, false); break;
                case Phase.Defense: _hud.SetButtons("Savunma Zarı At", free, null, false); break;
                case Phase.Main2: _hud.SetButtons("Turu Bitir", free, null, false); break;
                default: _hud.SetButtons(null, false, null, false); break;
            }
        }

        private static string Hint(MatchController m, bool ai)
        {
            if (ai) return "Rakip hamlesini yapıyor.";
            switch (m.Phase)
            {
                case Phase.Main1: return "Kart oyna ya da enerji için kart feda et.";
                case Phase.Roll: return m.Dice.HasRolled ? "Tutmak istediğin zarlara tıkla, sonra yeniden at." : "Zarları at.";
                case Phase.Attack:
                    return m.AvailableAbilities().Count > 0 ? "Panelinde parlayan bir yeteneğe tıkla." : "Uygun yetenek yok: pas geç.";
                case Phase.Defense: return "Savunma kartı oynayabilir, sonra savunma zarı atabilirsin.";
                case Phase.Main2: return "Kart oynayabilir ya da turu bitirebilirsin.";
                case Phase.GameOver: return "";
                default: return "";
            }
        }

        private void FixedUpdate()
        {
            // Zar animasyonu bitince düğmelerin yeniden etkinleşmesi için.
            if (Tray.Busy) _dirty = true;
        }
    }
}
