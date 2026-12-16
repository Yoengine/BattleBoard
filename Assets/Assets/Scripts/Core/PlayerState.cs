using System;
using System.Collections.Generic;

namespace ZarDuello.Core
{
    public enum StatusType
    {
        Zehir,          // tur başında hasar verir, her tur 1 azalır (kalkanı deler)
        Sersemletme,    // bir sonraki zar aşamasında 1 atış hakkı eksik
        Kalkan,         // gelen hasarı emer
        // Büyücünün tokenleri (oyuncu kendi isteğiyle harcar):
        Koruma,         // savunma kartı yerine: gelen saldırının yarısını engeller (yukarı yuvarlanır)
        Ates,           // saldırı 6'nın üstündeyse savunulamaz yapar
        BuyuCemberi     // saldırıya +4 hasar
    }

    /// <summary>Bir oyuncunun can, enerji, durum efektleri ve kalıcı geliştirmeleri.</summary>
    public sealed class PlayerState
    {
        public const int DefaultMaxHp = 30;
        public const int MaxStatusStack = 9;
        /// <summary>Tokenlerden en fazla 1 tane tutulur; fazlası yok olur (kullanıcı kararı).</summary>
        public const int MaxTokenStack = 1;

        /// <summary>Büyücünün tokenleri mi (Koruma, Ateş, Büyü Çemberi)?</summary>
        public static bool IsToken(StatusType t) => t == StatusType.Koruma || t == StatusType.Ates || t == StatusType.BuyuCemberi;

        public int Index { get; }
        public string Name { get; set; }
        public HeroDef Hero { get; }
        public int MaxHp { get; }
        public int Hp { get; private set; }
        public int Energy { get; private set; }
        public bool IsDead => Hp <= 0;

        /// <summary>Bir sonraki saldırıya eklenecek hasar (kartlarla birikir, saldırıda sıfırlanır).</summary>
        public int NextAttackBonus { get; set; }
        /// <summary>Kalıcı geliştirmeler.</summary>
        public int PermanentDamageBonus { get; set; }
        public int PermanentBlockBonus { get; set; }
        /// <summary>Bu tur zar aşamasına eklenecek atış hakkı.</summary>
        public int BonusRollsThisTurn { get; set; }

        private readonly int[] _status = new int[6];

        public readonly List<CardDef> Deck = new List<CardDef>();
        public readonly List<CardDef> Hand = new List<CardDef>();
        public readonly List<CardDef> Discard = new List<CardDef>();

        public event Action Changed;

        public PlayerState(int index, string name, HeroDef hero, int maxHp = DefaultMaxHp)
        {
            Index = index;
            Name = name;
            Hero = hero;
            MaxHp = maxHp;
            Hp = maxHp;
        }

        public int Status(StatusType type) => _status[(int)type];

        public void AddStatus(StatusType type, int amount)
        {
            int i = (int)type;
            int max = IsToken(type) ? MaxTokenStack : MaxStatusStack;
            _status[i] = Math.Max(0, Math.Min(max, _status[i] + amount));
            Notify();
        }

        public void ClearStatus(StatusType type)
        {
            _status[(int)type] = 0;
            Notify();
        }

        /// <summary>Hasar uygular. Kalkan önce emer (ignoreShield değilse). Gerçek can kaybını döner.</summary>
        public int TakeDamage(int amount, bool ignoreShield = false)
        {
            if (amount <= 0) return 0;
            if (!ignoreShield)
            {
                int shield = Status(StatusType.Kalkan);
                int absorbed = Math.Min(shield, amount);
                _status[(int)StatusType.Kalkan] = shield - absorbed;
                amount -= absorbed;
            }
            int before = Hp;
            Hp = Math.Max(0, Hp - amount);
            Notify();
            return before - Hp;
        }

        public int Heal(int amount)
        {
            if (amount <= 0) return 0;
            int before = Hp;
            Hp = Math.Min(MaxHp, Hp + amount);
            Notify();
            return Hp - before;
        }

        public void GainEnergy(int amount)
        {
            Energy = Math.Max(0, Energy + amount);
            Notify();
        }

        /// <summary>Kullanılmayan enerji yok olur.</summary>
        public void ResetEnergy()
        {
            Energy = 0;
            Notify();
        }

        public bool SpendEnergy(int amount)
        {
            if (amount > Energy) return false;
            Energy -= amount;
            Notify();
            return true;
        }

        public void Notify() => Changed?.Invoke();
    }
}
