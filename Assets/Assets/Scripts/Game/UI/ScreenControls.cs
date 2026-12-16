using UnityEngine;
using UnityEngine.UI;

namespace ZarDuello.Game
{
    /// <summary>
    /// Sol üstteki ekran düğmeleri: tam ekran / pencere geçişi ve sesi açma / kapama.
    /// Ses tercihi PlayerPrefs'te saklanır, her sahnede aynı kalır.
    /// </summary>
    public static class ScreenControls
    {
        private const string SoundKey = "ZarDuello.SesKapali";
        private const float Size = 56f, Margin = 16f;

        public static bool Muted => PlayerPrefs.GetInt(SoundKey, 0) == 1;

        /// <summary>Kayıtlı ses tercihini uygular (sahne açılışında çağrılır).</summary>
        public static void ApplySaved() => AudioListener.volume = Muted ? 0f : 1f;

        public static void Create(Transform canvas, GameAssets assets)
        {
            ApplySaved();
            IconButton("Tam Ekran", canvas, assets.iconFullscreen, 0, ToggleFullscreen);
            RawImage soundIcon = null;
            soundIcon = IconButton("Ses", canvas, Muted ? assets.iconSoundOff : assets.iconSoundOn, 1, () =>
            {
                PlayerPrefs.SetInt(SoundKey, Muted ? 0 : 1);
                PlayerPrefs.Save();
                ApplySaved();
                soundIcon.texture = Muted ? assets.iconSoundOff : assets.iconSoundOn;
            });
        }

        private static void ToggleFullscreen()
        {
            if (Screen.fullScreenMode == FullScreenMode.Windowed)
            {
                var r = Screen.currentResolution;
                Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            }
            else
                Screen.SetResolution(Mathf.RoundToInt(Screen.currentResolution.width * 0.75f),
                    Mathf.RoundToInt(Screen.currentResolution.height * 0.75f), FullScreenMode.Windowed);
        }

        private static RawImage IconButton(string name, Transform canvas, Texture icon, int slot, System.Action onClick)
        {
            var back = Ui.Image(name, canvas, new Color(0.1f, 0.09f, 0.13f, 0.8f));
            back.rectTransform.Anchor(new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(Margin + slot * (Size + 10), -Margin), new Vector2(Size, Size));
            var btn = back.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick());
            var img = Ui.Raw("İkon", back.transform, icon);
            img.rectTransform.Stretch(6);
            img.raycastTarget = false;
            return img;
        }
    }
}
