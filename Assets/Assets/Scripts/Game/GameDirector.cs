using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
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
        public bool Busy => Tray.Busy || _hud.OverlayOpen || _hud.ChoiceOpen;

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
            var p1 = new PlayerState(0, GameSession.Player1Name, GameSession.Player1Hero ?? HeroDatabase.ColTuccari);
            var p2 = new PlayerState(1, GameSession.Mode == GameMode.VsComputer ? "Bilgisayar" : GameSession.Player2Name,
                GameSession.Player2Hero ?? HeroDatabase.ColTuccari);
            Match = new MatchController(p1, p2);
            if (GameSession.Mode == GameMode.VsComputer) _ai = ComputerPlayerFactory.Create(this, p2);

            BuildUi();

            Match.Changed += () => _dirty = true;
            Match.Logged += _hud.AddLog;
            Match.Damaged += OnDamaged;
            Match.Healed += (p, n) =>
            {
                if (n <= 0) return;
                _hud.Toast($"{p.Name} +{n} can", new Color(0.5f, 1f, 0.5f));
                _sound.Play(_assets.sfxHeal, 0.8f);
            };
            Match.AbilityUsed += (p, a) => { _hud.Toast($"{p.Name}: {a.Name}!", Ui.Gold); _sound.Play(_assets.sfxAbility, 0.9f); };
            Match.CardPlayed += (p, c) => Play(_assets.cardPlace);
            Match.CardSacrificed += (p, c) => Play(_assets.chips);
            Match.SacrificeUndone += (p, c) => Play(_assets.cardSlide);
            Match.CardDrawn += (p, c) => Play(_assets.cardSlide);
            Match.GameEnded += OnGameEnded;
            Tray.DieClicked += OnDieClicked;
            // Kart zarları değiştirince masadaki zarlar da güncellenir.
            Match.DiceChangedByCard += () => { if (Match.TargetDice != null) Tray.ShowValues(Match.TargetDice); };

            Match.Start();
        }

        private void BuildUi()
        {
            var canvas = Ui.CreateCanvas("HUD");
            MenuStyle.Init(_assets);
            _sound = GameAudio.Create(_assets.musicMatch, _assets.sfxClick);
            CardZoomView.Create();
            var table = Tray.transform.parent;
            var cam = Camera.main;
            _panels = new PlayerPanelView[2];
            _zoneOutlines = new GameObject[2];
            _prompts = new Text[2];
            _sideObjects = new List<Transform>[2];
            _decks = new CardPileView[2];
            _discards = new CardPileView[2];
            for (int i = 0; i < 2; i++)
            {
                int idx = i;
                // Oyuncu panosu masanın üzerinde (yakın yarı 1. oyuncu, karşı yarı 2. oyuncu).
                var zone = BoardLayout.BuildHeroZone(table, _assets, i, HeroVisuals.Zone(_assets, Match.Players[i].Hero), TableBuilder.TableSize);
                _zoneOutlines[i] = BoardLayout.BuildZoneOutline(table, _assets, i, TableBuilder.TableSize);
                _prompts[i] = BoardLayout.BuildPromptLabel(table, i, cam);
                var board = BoardLayout.BuildBoard(table, _assets, i, cam);
                _panels[i] = new PlayerPanelView(board, _assets, Match.Players[i]);
                _panels[i].Root.Stretch();
                _decks[i] = new CardPileView(table, _assets, BoardLayout.PileCenter(i, 0), "Deste", false, cam);
                _discards[i] = new CardPileView(table, _assets, BoardLayout.PileCenter(i, 1), "Atılan", true, cam);
                // Hotseat'te taraf değişince yansıtılacak nesneler (z ekseninde).
                _sideObjects[i] = new List<Transform> { board.parent, _decks[i].Root, _discards[i].Root };
                if (zone != null) _sideObjects[i].Add(zone.transform);
                foreach (Transform edge in _zoneOutlines[i].transform) _sideObjects[i].Add(edge);
                _panels[i].AbilityClicked += a => { if (IsHumanTurn(Match.Players[idx])) OnAbilityClicked(a); };
                _panels[i].PassiveClicked += () => OnPassiveClicked(Match.Players[idx]);
            }

            _hand = new HandView(canvas.transform, _assets);
            ScreenControls.Create(canvas.transform, _assets);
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
        private GameObject[] _zoneOutlines;
        private Text[] _prompts;
        private PlayerState HandOwner => _ai != null ? Match.Players[1 - _ai.Player.Index] : Match.Controller;

        private List<Transform>[] _sideObjects;
        private GameAudio _sound;
        private const int BigHit = 8;
        /// <summary>Ses için önceki durum: söz sahibi ve oyuncuların token sayıları.</summary>
        private PlayerState _soundController;
        private int[,] _lastTokens;
        private static readonly StatusType[] SoundTokens =
            { StatusType.Koruma, StatusType.Ates, StatusType.BuyuCemberi, StatusType.Kervan, StatusType.Su };

        /// <summary>
        /// Söz bir insana geçince (sıra ya da tepki sorusu) uyarı sesi; token kazanınca ve harcayınca ses.
        /// İlk çağrıda yalnızca durumu kaydeder.
        /// </summary>
        private void UpdateSounds(MatchController m)
        {
            bool first = _lastTokens == null;
            if (first) _lastTokens = new int[2, SoundTokens.Length];
            if (!first && m.Phase != Phase.GameOver && m.Controller != _soundController && !IsAi(m.Controller))
                _sound.Play(_assets.sfxTurnAlert, 0.7f);
            _soundController = m.Controller;
            bool gained = false, spent = false;
            for (int i = 0; i < 2; i++)
                for (int k = 0; k < SoundTokens.Length; k++)
                {
                    int n = m.Players[i].Status(SoundTokens[k]);
                    if (!first && n > _lastTokens[i, k]) gained = true;
                    if (!first && n < _lastTokens[i, k]) spent = true;
                    _lastTokens[i, k] = n;
                }
            if (gained) _sound.Play(_assets.sfxTokenGain, 0.8f);
            if (spent) _sound.Play(_assets.sfxTokenSpend, 0.8f);
        }
        /// <summary>Hotseat'te 2. oyuncunun sırası: taraflar yer değiştirmiş, 2. oyuncu yakın yarıda.</summary>
        private bool _swapped;

        /// <summary>Oyuncunun oturduğu yarı: 0 yakın (kameraya dönük), 1 karşı.</summary>
        private int SeatOf(PlayerState p) => _swapped ? 1 - p.Index : p.Index;
        private int SideOf(PlayerState p) => SeatOf(p) == 0 ? +1 : -1;

        /// <summary>
        /// Hotseat'te sırası gelen oyuncunun panosu yakın yarıya gelir: iki oyuncunun tarafları
        /// z ekseninde yansıtılarak yer değiştirir. Bilgisayara karşı oyunda insan hep yakın yarıdadır.
        /// </summary>
        private void UpdateSeats(MatchController m)
        {
            bool want = _ai == null && m.Phase != Phase.GameOver ? m.Active.Index == 1 : _swapped;
            if (want == _swapped) return;
            _swapped = want;
            for (int i = 0; i < 2; i++)
                foreach (var t in _sideObjects[i])
                {
                    var pos = t.localPosition;
                    t.localPosition = new Vector3(pos.x, pos.y, -pos.z);
                }
        }

        private void Play(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return;
            _audio.PlayOneShot(clips[Random.Range(0, clips.Length)], 0.8f);
        }

        // ------------------------------------------------------------- eylemler

        public bool DoGoToBattle()
        {
            if (Busy || !Match.GoToBattle()) return false;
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
            Tray.SetAtlas(HeroVisuals.DiceAtlas(_assets, Match.Active.Hero));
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
        public bool DoSelectAbility(int i, AbilityOptions options = null) => !Busy && Match.SelectAbility(i, options);
        public bool DoUseProtection() => !Busy && Match.InResponse && Match.UseProtection(Match.Controller);

        /// <summary>İnsan oyuncu yeteneğe tıkladı: büyücünün token seçimleri varsa önce sorulur.</summary>
        private void OnAbilityClicked(int a)
        {
            if (!Match.AvailableAbilities().Contains(a)) return;
            if (!MageFlow.NeedsOptions(Match, a)) { DoSelectAbility(a); return; }
            MageFlow.AskAbilityOptions(this, _hud, a, opt => { _hud.HideChoice(); _dirty = true; DoSelectAbility(a, opt); });
            _dirty = true;
        }

        /// <summary>Pasif kutusuna tıklandı: büyücünün zar bükmesi.</summary>
        private void OnPassiveClicked(PlayerState p)
        {
            if (Busy || IsAi(p)) return;
            if (!Match.CanNudgeDice(p, out var reason)) { _hud.Toast(reason, new Color(1f, 0.6f, 0.5f)); return; }
            MageFlow.AskNudge(this, _hud, p, (card, die, delta) =>
            {
                _hud.HideChoice();
                _dirty = true;
                Match.NudgeDie(p, card, die, delta);
            });
            _dirty = true;
        }
        public bool DoSkipAttack() => !Busy && Match.SkipAttack();

        public bool DoDefenseRoll()
        {
            if (Busy) return false;
            var idx = Match.BeginDefenseRoll();
            if (idx.Length == 0) return false;
            Tray.SetActiveCount(Match.DefenseDice.Count);
            Tray.SetAtlas(HeroVisuals.DiceAtlas(_assets, Match.Opponent.Hero));
            Tray.ClearHeld();
            Tray.Roll(idx, SideOf(Match.Opponent), (i, f) => Match.CompleteDefenseRoll(i, f));
            _dirty = true;
            return true;
        }

        public bool DoEndTurn(System.Collections.Generic.IList<int> discard = null) => !Busy && Match.EndTurn(discard);

        /// <summary>İnsan oyuncu turu bitiriyor: el sınırını aşıyorsa atılacak kartları seçer.</summary>
        private void OnEndTurnClicked()
        {
            var p = Match.Active;
            int over = Match.HandOverflow(p);
            if (over == 0) { DoEndTurn(); return; }
            MageFlow.AskCards(this, _hud, p, $"El sınırı {MatchController.HandLimitOf(p)}: atılacak {over} kartı seç", over, over,
                picked => { _hud.HideChoice(); _dirty = true; DoEndTurn(picked); });
            _dirty = true;
        }

        /// <summary>Tepki penceresinde söz sahibi kart oynamıyor.</summary>
        public bool DoPass() => !Busy && Match.InResponse && Match.Pass(Match.Controller);

        /// <summary>
        /// Kart oynar. Hedef seçtiren bir kartta hedef verilmezse (insan oyuncu) seçim paneli açılır
        /// ve kart hedef seçilince oynanır.
        /// </summary>
        public bool DoPlayCard(int playerIndex, int handIndex, CardTarget target = null)
        {
            if (Busy) return false;
            var p = Match.Players[playerIndex];
            if (handIndex < 0 || handIndex >= p.Hand.Count) return false;
            var card = p.Hand[handIndex];
            if (!Match.CanPlay(p, card, out var reason)) { _hud.Toast(reason, new Color(1f, 0.6f, 0.5f)); return false; }
            if (card.NeedsTarget && target == null)
            {
                if (IsAi(p)) return false;
                new CardTargetFlow(this, _hud, p, card, t => FinishTargetedPlay(p, card, t)).Start();
                _dirty = true;
                return true;
            }
            return Match.PlayCard(p, handIndex, target);
        }

        private void FinishTargetedPlay(PlayerState p, CardDef card, CardTarget t)
        {
            _hud.HideChoice();
            _dirty = true;
            int i = p.Hand.IndexOf(card);   // seçim sırasında el değişmedi ama yine de kartı yeniden bul
            if (i < 0) return;
            if (!Match.IsValidTarget(p, card, t, out var reason)) { _hud.Toast(reason, new Color(1f, 0.6f, 0.5f)); return; }
            Match.PlayCard(p, i, t);
        }

        /// <summary>Seçim paneli kapandı (vazgeçildi).</summary>
        internal void CancelChoice() { _hud.HideChoice(); _dirty = true; }

        public bool DoSacrifice(int playerIndex, int handIndex) => !Busy && Match.SacrificeCard(Match.Players[playerIndex], handIndex);
        public bool DoUndoSacrifice(int playerIndex) => !Busy && Match.UndoSacrifice(Match.Players[playerIndex]);

        // ----------------------------------------------------------- girdiler

        private void OnDieClicked(int die)
        {
            if (Match.Phase == Phase.Battle && Match.BattleStep == BattleStep.Roll && IsHumanControl()) DoToggleHold(die);
        }

        private void OnPrimary()
        {
            if (!IsHumanControl()) return;
            if (Match.InResponse) { DoPass(); return; }
            switch (Match.Phase)
            {
                case Phase.Main1: DoGoToBattle(); break;
                case Phase.Battle:
                    if (Match.BattleStep == BattleStep.Roll) DoRoll();
                    else if (Match.BattleStep == BattleStep.Ability) DoSkipAttack();
                    break;
                case Phase.Defence: DoDefenseRoll(); break;
                case Phase.Main2: OnEndTurnClicked(); break;
            }
        }

        private void OnSecondary()
        {
            if (!IsHumanControl()) return;
            if (Match.InResponse) { OnPlayCardButton(); return; }
            if (Match.Phase == Phase.Battle && Match.BattleStep == BattleStep.Roll) DoGoToAttack();
        }

        /// <summary>Tepki penceresindeki "Kart Oyna": tek oynanabilir kart varsa onu oynar, yoksa seçtirir.</summary>
        private void OnPlayCardButton()
        {
            var p = Match.Controller;
            var playable = PlayableCards(p);
            if (Match.CanUseProtection(p))
            {
                // Koruma tokeni savunma kartı yerine kullanılabilir.
                var options = new System.Collections.Generic.List<(string, System.Action)>
                    { ("Koruma tokeni kullan (yarı hasar)", () => { _hud.HideChoice(); _dirty = true; DoUseProtection(); }) };
                if (playable.Count > 0) options.Add(("Kart oyna", () => { CancelChoice(); _hud.Toast("Oynayacağın kartın altındaki \"Oyna\" düğmesine bas.", Ui.Gold); }));
                _hud.ShowChoice("Savunma", options, CancelChoice);
                _dirty = true;
                return;
            }
            if (playable.Count == 1) DoPlayCard(p.Index, playable[0]);
            else _hud.Toast("Oynayacağın kartın altındaki \"Oyna\" düğmesine bas.", Ui.Gold);
        }

        private System.Collections.Generic.List<int> PlayableCards(PlayerState p)
        {
            var list = new System.Collections.Generic.List<int>();
            for (int i = 0; i < p.Hand.Count; i++) if (Match.CanPlay(p, p.Hand[i])) list.Add(i);
            return list;
        }

        private void OnDamaged(PlayerState p, int amount)
        {
            if (amount <= 0) return;
            _panels[p.Index].FlashDamage();
            _hud.Toast($"{p.Name} -{amount}", new Color(1f, 0.4f, 0.4f));
            // Büyük vuruş (8 ve üstü) daha ağır bir ses çıkarır.
            _sound.Play(amount >= BigHit ? _assets.sfxHitBig : _assets.sfxHit);
        }

        private void OnGameEnded(PlayerState winner)
        {
            _dirty = true;
            // Bilgisayara karşı insan kaybettiyse kaybetme, diğer durumlarda kazanma sesi.
            bool humanLost = _ai != null && winner == _ai.Player;
            _sound.FadeMusic(0.08f);
            _sound.Play(humanLost ? _assets.sfxLose : _assets.sfxWin);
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
            string why = Match.InResponse ? "Tepki sırası" : Match.Phase == Phase.Defence ? "Savunma sırası" : "Sıra";
            _hud.ShowOverlay($"{why}: {c.Name}", "Kartlarını rakibin görmesin.\nHazır olunca devam et.", "Hazırım",
                () => { _hud.HideOverlay(); _dirty = true; });
        }

        private void Refresh()
        {
            var m = Match;
            UpdateSeats(m);
            UpdateSounds(m);
            for (int i = 0; i < 2; i++)
            {
                var p = m.Players[i];
                _panels[i].Refresh(m, p);
                // Sıra kimdeyse (tepki penceresinde söz sahibi) onun masa yarısının çevresi parlar.
                if (_zoneOutlines[i] != null) _zoneOutlines[i].SetActive(m.Phase != Phase.GameOver && m.Controller == p);
                _decks[i].Set(p.Deck.Count, null);
                // Feda edilen (kapalı) kart yığının üstündeyse yüzü gösterilmez.
                _discards[i].Set(p.Discard.Count, p.Discard.Count > 0 && !p.DiscardTopHidden ? p.Discard[p.Discard.Count - 1] : null);
            }
            _hand.Refresh(m, HandOwner);
            // Elin sahibine sorulan soru, orta şeritte onun oturduğu yarıda yazar (yazı yerleri yarıya bağlıdır).
            for (int s = 0; s < 2; s++)
                if (_prompts[s] != null) _prompts[s].text = SeatOf(HandOwner) == s && m.Phase != Phase.GameOver ? _hand.Title : "";
            _hud.SetPhase(m.Phase);
            // Zarlar, onları atan kahramanın zarı: Defence'ta pasifin, diğer zamanlarda aktifin.
            if (m.Phase != Phase.GameOver)
                Tray.SetAtlas(HeroVisuals.DiceAtlas(_assets, (m.Phase == Phase.Defence ? m.Opponent : m.Active).Hero));

            bool ai = IsAi(m.Controller) && m.Phase != Phase.GameOver;
            // Ör. "Tur 3 — Battle — Tepki: Oyuncu 2"
            string who = m.Phase == Phase.GameOver ? "" : $" — {(m.InResponse ? "Tepki" : "Sıra")}: {m.Controller.Name}";
            _hud.SetBanner($"Tur {m.TurnNumber} — {PhaseInfo.Name(m.Phase)}{who}", Hint(m, ai, _hud.ChoiceOpen));

            bool battleDice = m.Phase == Phase.Battle && m.BattleStep != BattleStep.Response && m.Dice.HasRolled;
            if (battleDice)
            {
                var r = m.CurrentResult;
                // Kahramana özel zarda sayı kombinasyonu adı yanıltıcı olur: yalnızca zarlar yazılır.
                string best = m.Active.Hero.Dice == null ? $"\nEn iyi: {r.BestComboName}" : "";
                _hud.SetCombo($"Zarlar: {MatchController.FacesText(m.Dice.Values, m.Active.Hero.Dice)}{best}");
            }
            else if (m.Phase == Phase.Battle && m.Pending != null)
                _hud.SetCombo($"Bekleyen yetenek: {m.Pending.Ability.Name}\n{OutcomeText(m.Pending.Outcome)}");
            else if (m.Phase == Phase.Defence && m.Pending != null)
                _hud.SetCombo($"Gelen saldırı: {m.Pending.Ability.Name} ({m.Pending.Outcome.Damage} hasar)\n" +
                    (m.Pending.DefenceRolled ? $"Engel: {m.TotalBlock}, yansıtma: {m.Pending.Reflect}" : $"Engel: {m.TotalBlock}"));
            else _hud.SetCombo("");

            if (ai) { _hud.SetButtons("Bilgisayar düşünüyor…", false, null, false); return; }
            bool free = !Tray.Busy;
            if (m.InResponse)
            {
                bool protect = m.CanUseProtection(m.Controller);
                _hud.SetButtons("Pas", free, protect ? "Kart / Koruma" : "Kart Oyna", free && (protect || PlayableCards(m.Controller).Count > 0));
                return;
            }
            switch (m.Phase)
            {
                case Phase.Main1: _hud.SetButtons("Saldırı Fazına Geç", free, null, false); break;
                case Phase.Battle when m.BattleStep == BattleStep.Roll:
                    _hud.SetButtons($"Zar At ({m.Dice.RollsLeft} hak)", free && m.Dice.CanRoll,
                        "Yetenek Seç", free && m.Dice.HasRolled);
                    break;
                case Phase.Battle when m.BattleStep == BattleStep.Ability:
                    _hud.SetButtons("Yetenek Kullanma", free, null, false); break;
                case Phase.Defence: _hud.SetButtons("Savunma Zarı At", free, null, false); break;
                case Phase.Main2: _hud.SetButtons("Turu Bitir", free, null, false); break;
                default: _hud.SetButtons(null, false, null, false); break;
            }
        }

        private static string OutcomeText(AbilityOutcome o)
        {
            var parts = new System.Collections.Generic.List<string>();
            if (o.Damage > 0) parts.Add($"{o.Damage} hasar");
            if (o.Poison > 0) parts.Add($"{o.Poison} Zehir");
            if (o.Stun > 0) parts.Add("Sersemletme");
            if (o.Heal > 0) parts.Add($"{o.Heal} can");
            if (o.Shield > 0) parts.Add($"{o.Shield} Kalkan");
            if (o.Draw > 0) parts.Add($"{o.Draw} kart");
            if (o.Unblockable) parts.Add("savunulamaz");
            return string.Join(", ", parts);
        }

        private static string Hint(MatchController m, bool ai, bool choosing)
        {
            if (ai) return m.InResponse ? "Rakip tepki vermeyi düşünüyor." : "Rakip hamlesini yapıyor.";
            if (choosing) return "Kartın hedefini seçim panelinden seç (ya da vazgeç).";
            if (m.InResponse && m.Window.Kind == ResponseKind.LastDefence)
                return "Savunma sonu: savunma kartı oynayacak mısın? Kartın \"Oyna\" düğmesine bas ya da Pas geç.";
            if (m.InResponse) return "Kart oynamak istiyor musun? Kartın \"Oyna\" düğmesine bas ya da Pas geç.";
            switch (m.Phase)
            {
                case Phase.Main1: return "1. Ana Faz kartı oyna ya da enerji için kart feda et.";
                case Phase.Battle when m.BattleStep == BattleStep.Roll:
                    return m.Dice.HasRolled ? "Tutmak istediğin zarlara tıkla, yeniden at ya da yetenek seç." : "Zarları at.";
                case Phase.Battle:
                    return m.AvailableAbilities().Count > 0 ? "Panelinde parlayan bir yeteneğe tıkla." : "Uygun yetenek yok: yetenek kullanma.";
                case Phase.Defence: return "Savunma zarını at. Ardından tepki penceresi açılır.";
                case Phase.Main2: return "2. Ana Faz kartı oynayabilir ya da turu bitirebilirsin.";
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
