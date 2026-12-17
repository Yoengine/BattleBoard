using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ZarDuello.Game
{
    /// <summary>
    /// Sahne başına bir tane: arka plan müziği (döngü) ve arayüz tıklama sesi.
    /// Ses kapatma düğmesi AudioListener.volume ile her şeyi kıstığı için ayrıca bir şey gerekmez.
    /// Tıklama sesi her tıklamada, imlecin altında etkileşime açık bir düğme (Selectable) varsa çalar;
    /// böylece menü, pencere, el kartı ve masadaki yetenek düğmeleri tek yerden ses kazanır.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        private const float MusicVolume = 0.35f;
        private AudioSource _music, _sfx;
        private AudioClip _click;
        private PointerEventData _pointer;
        private EventSystem _pointerOwner;
        private readonly System.Collections.Generic.List<RaycastResult> _hits = new System.Collections.Generic.List<RaycastResult>();

        public static GameAudio Instance { get; private set; }

        public static GameAudio Create(AudioClip music, AudioClip click)
        {
            var go = new GameObject("Ses ve Müzik");
            var a = go.AddComponent<GameAudio>();
            a._music = go.AddComponent<AudioSource>();
            a._music.clip = music;
            a._music.loop = true;
            a._music.volume = MusicVolume;
            a._music.playOnAwake = false;
            if (music != null) a._music.Play();
            a._sfx = go.AddComponent<AudioSource>();
            a._sfx.playOnAwake = false;
            a._click = click;
            Instance = a;
            return a;
        }

        public void Play(AudioClip clip, float volume = 1f)
        {
            if (clip != null) _sfx.PlayOneShot(clip, volume);
        }

        /// <summary>Maç bitince müzik kısılır, kazanma/kaybetme sesi duyulsun.</summary>
        public void FadeMusic(float volume) => _music.volume = volume;

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Update()
        {
            var mouse = Mouse.current;
            if (_click == null || mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            var es = EventSystem.current;
            if (es == null) return;
            if (_pointer == null || _pointerOwner != es) { _pointer = new PointerEventData(es); _pointerOwner = es; }
            _pointer.position = mouse.position.ReadValue();
            _hits.Clear();
            es.RaycastAll(_pointer, _hits);
            if (_hits.Count == 0 || _hits[0].gameObject == null) return;
            var sel = _hits[0].gameObject.GetComponentInParent<Selectable>();
            if (sel != null && sel.IsInteractable()) _sfx.PlayOneShot(_click, 0.7f);
        }
    }
}
