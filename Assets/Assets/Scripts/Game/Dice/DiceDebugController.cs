using UnityEngine;
using UnityEngine.InputSystem;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>
    /// Zar sistemini tek başına denemek için: Boşluk = at, zara tık = tut, R = yeni tur.
    /// Tur yöneticisi gelince yerini maç akışına bırakır.
    /// </summary>
    public sealed class DiceDebugController : MonoBehaviour
    {
        private DiceTray _tray;
        private readonly DiceSet _set = new DiceSet();
        private string _status = "Boşluk: zar at";

        public DiceSet Set => _set;

        public void Init(DiceTray tray)
        {
            _tray = tray;
            _tray.DieClicked += OnDieClicked;
            _set.ResetTurn();
        }

        private void OnDestroy()
        {
            if (_tray != null) _tray.DieClicked -= OnDieClicked;
        }

        public void Roll()
        {
            if (_tray.Busy || !_set.CanRoll) return;
            _tray.Roll(_set.UnheldIndices(), +1, (idx, faces) =>
            {
                _set.ApplyRoll(idx, faces);
                var r = new DiceResult(_set.Values);
                _status = $"Zarlar: {string.Join(", ", System.Array.ConvertAll(_set.Values, DiceFaceInfo.Name))} | " +
                          $"En iyi: {r.BestComboName} | Kalan atış: {_set.RollsLeft}";
                Debug.Log("[Zar] " + _status);
            });
        }

        private void OnDieClicked(int i)
        {
            if (_set.ToggleHold(i)) _tray.SetHeld(i, _set.IsHeld(i));
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.spaceKey.wasPressedThisFrame) Roll();
            if (kb.rKey.wasPressedThisFrame)
            {
                _set.ResetTurn();
                _tray.ClearHeld();
                _status = "Yeni tur. Boşluk: zar at";
            }
        }

        private void OnGUI()
        {
            GUI.Label(new Rect(12, 12, 900, 24), _status);
        }
    }
}
