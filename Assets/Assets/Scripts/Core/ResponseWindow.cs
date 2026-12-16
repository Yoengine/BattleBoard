using System;

namespace ZarDuello.Core
{
    /// <summary>Tepki penceresinin hangi aşamada açıldığı; kimin başlayacağını ve kapanma kuralını belirler.</summary>
    public enum ResponseKind
    {
        /// <summary>Battle: söz pasiften başlar, pasif pas deyince kapanır.</summary>
        Battle,
        /// <summary>Defence: söz aktiften başlar, pasif söz aldıktan sonra aktif pas deyince kapanır.</summary>
        Defence,
        /// <summary>Defence sonu: yalnızca pasife "savunma kartı oynayacak mısın?" diye sorulur; pas deyince kapanır.</summary>
        LastDefence
    }

    /// <summary>
    /// Tepki penceresi: iki oyuncu sırayla "Kart oynamak istiyor musun?" sorusuna cevap verir.
    /// Kartın kendisini bu sınıf oynatmaz (MatchController oynatır); burada yalnızca söz sırası
    /// ve pencerenin ne zaman kapanacağı tutulur. Bu yüzden tek başına test edilebilir.
    /// </summary>
    public sealed class ResponseWindow
    {
        public ResponseKind Kind { get; }
        public int ActiveIndex { get; }
        public int PassiveIndex => 1 - ActiveIndex;

        /// <summary>Şu an söz hakkı olan oyuncunun indeksi.</summary>
        public int Holder { get; private set; }
        public bool IsOpen { get; private set; } = true;

        /// <summary>Pasif oyuncu bu pencerede en az bir kez söz aldı mı?</summary>
        public bool PassiveHasSpoken { get; private set; }
        /// <summary>Bir önceki cevap pas mıydı?</summary>
        private bool _lastWasPass;

        /// <summary>Söz yeni bir oyuncuya geçti (oyuncu indeksi).</summary>
        public event Action<int> PriorityChanged;
        public event Action<int> Played;
        public event Action<int> Passed;
        public event Action Closed;

        public ResponseWindow(ResponseKind kind, int activeIndex)
        {
            Kind = kind;
            ActiveIndex = activeIndex;
            // Battle'da ve Defence sonunda önce pasife, Defence'ta önce aktife sorulur.
            Holder = kind == ResponseKind.Defence ? ActiveIndex : PassiveIndex;
            if (Holder == PassiveIndex) PassiveHasSpoken = true;
        }

        /// <summary>Söz sahibi bir kart oynadı: söz karşı tarafa geçer (Defence sonunda pasifte kalır).</summary>
        public bool Play(int player)
        {
            if (!IsOpen || player != Holder) return false;
            _lastWasPass = false;
            Played?.Invoke(player);
            GiveTo(Kind == ResponseKind.LastDefence ? player : 1 - player);
            return true;
        }

        /// <summary>Söz sahibi pas geçti: kurala göre ya pencere kapanır ya da söz karşıya geçer.</summary>
        public bool Pass(int player)
        {
            if (!IsOpen || player != Holder) return false;
            bool wasPass = _lastWasPass;
            _lastWasPass = true;
            Passed?.Invoke(player);

            if (ShouldClose(player, wasPass)) Close();
            else GiveTo(1 - player);
            return true;
        }

        private bool ShouldClose(int passer, bool previousWasPass)
        {
            if (Kind == ResponseKind.Battle)
                return passer == PassiveIndex; // aktifin cevabı ne olursa olsun söz pasife döner
            if (Kind == ResponseKind.LastDefence)
                return true;                   // tek soru: pas deyince biter

            // Defence:
            if (passer == ActiveIndex) return PassiveHasSpoken;  // pasif söz aldıysa aktifin pası kapatır
            return previousWasPass;                               // aktif pas → pasif pas: kapanır
        }

        private void GiveTo(int player)
        {
            Holder = player;
            if (player == PassiveIndex) PassiveHasSpoken = true;
            PriorityChanged?.Invoke(player);
        }

        private void Close()
        {
            IsOpen = false;
            Closed?.Invoke();
        }
    }
}
