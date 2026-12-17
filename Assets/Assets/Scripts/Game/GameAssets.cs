using UnityEngine;

namespace ZarDuello.Game
{
    /// <summary>Sahnenin kod ile kurulması için gereken tüm asset referansları.</summary>
    [CreateAssetMenu(menuName = "ZarDuello/Game Assets", fileName = "GameAssets")]
    public sealed class GameAssets : ScriptableObject
    {
        [Header("Malzemeler")]
        public Material diceMaterial;
        public Material feltMaterial;
        public Material woodMaterial;
        public Material boardMaterial;
        public Material cardMaterial;

        [Header("Dokular")]
        public Texture2D cardBack;
        public Texture2D frameAttack;
        public Texture2D frameDefense;
        public Texture2D frameUtility;
        public Texture2D frameUpgrade;
        public Texture2D frameWhite;
        public Texture2D iconPoison;
        public Texture2D iconStun;
        public Texture2D iconShield;
        public Texture2D iconHeart;
        public Texture2D iconEnergy;
        public Texture2D iconSword;
        public Texture2D iconStar;
        public Texture2D iconBolt;
        public Texture2D iconSkull;
        public Texture2D playerBoard;
        public Texture2D diceAtlas;
        [Tooltip("Ana ekran yazı tipi: Zar Gotik (Germania One + Türkçe harfler, SIL OFL 1.1)")]
        public Font menuFont;
        public Texture2D menuPanel;
        public Texture2D menuButton;
        public Texture2D menuOrnament;
        public Texture2D menuTip;
        public Texture2D gamePanel;
        public Texture2D gameButton;
        public Texture2D gameBanner;
        [Header("Kahramana özel masa zeminleri (oyuncunun masa yarısı)")]
        public Texture2D zoneBuyucu;
        public Texture2D zoneKizilAkinci;
        public Texture2D zoneColTuccari;
        [Header("Kahramana özel pano görselleri (yetenek kutularının arkasında)")]
        [Tooltip("Kara Büyücü panosunun arka görseli (1720x1024, simgelerin üstü saydam)")]
        public Texture2D boardArtKaraBuyucu;
        [Tooltip("Adalet Şövalyesi panosunun arka görseli (1720x1024, simgelerin üstü saydam)")]
        public Texture2D boardArtAdaletSovalyesi;
        [Tooltip("Çöl Tüccarı panosunun arka görseli (1720x1024, simgelerin üstü saydam)")]
        public Texture2D boardArtColTuccari;
        public Texture2D iconFullscreen;
        public Texture2D iconSoundOn;
        public Texture2D iconSoundOff;
        [Header("Token ikonları (Tools~/gen_token_icons.py)")]
        public Texture2D tokenKoruma;
        public Texture2D tokenAtes;
        public Texture2D tokenBuyuCemberi;
        public Texture2D tokenKervan;
        public Texture2D tokenSu;
        public Texture2D tokenKasirga;
        [Tooltip("Adalet Şövalyesi'nin kendi zarı: 1-3 Kılıç, 4-5 Kalp, 6 Şimşek")]
        public Texture2D diceAtlasKizilAkinci;
        [Tooltip("Kara Büyücünün zarı: 1-2 Ateş, 3-4 Çember, 5 Kalkan, 6 Kitap")]
        public Texture2D diceAtlasBataklikCadisi;
        [Tooltip("Çöl Tüccarı'nın zarı: 1-2 Hançer, 3 Altın, 4-5 Vaha, 6 Deve")]
        public Texture2D diceAtlasColTuccari;

        [Header("Sesler")]
        public AudioClip[] diceThrow;
        public AudioClip diceShuffle;
        public AudioClip[] cardPlace;
        public AudioClip[] cardSlide;
        public AudioClip[] chips;
    }
}
