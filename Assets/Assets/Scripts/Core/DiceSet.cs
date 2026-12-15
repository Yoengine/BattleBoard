using System;

namespace ZarDuello.Core
{
    /// <summary>
    /// Bir oyuncunun zar eli: N zar, tutma bayrakları ve kalan atış hakkı.
    /// Tutulan zarlar yeniden atışta değişmez.
    /// </summary>
    public sealed class DiceSet
    {
        public const int DefaultDiceCount = 5;
        public const int DefaultRolls = 3;

        private readonly DiceFace[] _values;
        private readonly bool[] _held;

        public int Count => _values.Length;
        public int RollsLeft { get; private set; }
        public int RollsMade { get; private set; }
        public bool HasRolled => RollsMade > 0;
        public bool CanRoll => RollsLeft > 0 && !AllHeld;

        public event Action Changed;

        public DiceSet(int count = DefaultDiceCount)
        {
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            _values = new DiceFace[count];
            _held = new bool[count];
            for (int i = 0; i < count; i++) _values[i] = DiceFace.Kilic;
        }

        public DiceFace this[int index] => _values[index];
        public bool IsHeld(int index) => _held[index];

        public bool AllHeld
        {
            get
            {
                for (int i = 0; i < _held.Length; i++) if (!_held[i]) return false;
                return true;
            }
        }

        public DiceFace[] Values => (DiceFace[])_values.Clone();

        /// <summary>Yeni tur: tutmaları temizler ve atış hakkını ayarlar.</summary>
        public void ResetTurn(int rolls = DefaultRolls)
        {
            RollsLeft = Math.Max(0, rolls);
            RollsMade = 0;
            for (int i = 0; i < _held.Length; i++) _held[i] = false;
            Changed?.Invoke();
        }

        public void AddRolls(int amount)
        {
            RollsLeft = Math.Max(0, RollsLeft + amount);
            Changed?.Invoke();
        }

        /// <summary>Tutulmayan zarların indeksleri (atılacak olanlar).</summary>
        public int[] UnheldIndices()
        {
            int n = 0;
            var idx = new int[_values.Length];
            for (int i = 0; i < _values.Length; i++) if (!_held[i]) idx[n++] = i;
            Array.Resize(ref idx, n);
            return idx;
        }

        /// <summary>
        /// Dışarıda (ör. fizik zarlarıyla) belirlenmiş atış sonucunu uygular ve bir atış hakkı harcar.
        /// </summary>
        public bool ApplyRoll(int[] indices, DiceFace[] faces)
        {
            if (!CanRoll) return false;
            if (indices.Length != faces.Length) throw new ArgumentException("indeks/yüz sayısı uyuşmuyor");
            for (int k = 0; k < indices.Length; k++)
            {
                if (_held[indices[k]]) continue;
                _values[indices[k]] = faces[k];
            }
            RollsLeft--;
            RollsMade++;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Tutulmayan zarları RNG ile atar. Atılan zarların indeksleri döner.</summary>
        public int[] Roll(IRandom rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (!CanRoll) return Array.Empty<int>();

            var rolled = UnheldIndices();
            var faces = new DiceFace[rolled.Length];
            for (int k = 0; k < rolled.Length; k++) faces[k] = (DiceFace)rng.Range(1, 7);
            ApplyRoll(rolled, faces);
            return rolled;
        }

        /// <summary>İlk atıştan sonra zar tutulabilir.</summary>
        public bool ToggleHold(int index)
        {
            if (!HasRolled) return false;
            _held[index] = !_held[index];
            Changed?.Invoke();
            return true;
        }

        public void SetHeld(int index, bool held)
        {
            _held[index] = held;
            Changed?.Invoke();
        }

        /// <summary>Kart etkileri ve testler için zar değerini doğrudan ayarlar.</summary>
        public void SetValue(int index, DiceFace face)
        {
            _values[index] = face;
            Changed?.Invoke();
        }

        public void SetValues(params DiceFace[] faces)
        {
            if (faces.Length != _values.Length) throw new ArgumentException("Zar sayısı uyuşmuyor");
            Array.Copy(faces, _values, faces.Length);
            if (RollsMade == 0) RollsMade = 1;
            Changed?.Invoke();
        }
    }
}
