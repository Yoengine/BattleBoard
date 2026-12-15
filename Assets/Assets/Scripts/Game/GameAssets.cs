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
        public Texture2D iconPoison;
        public Texture2D iconStun;
        public Texture2D iconShield;
        public Texture2D iconHeart;
        public Texture2D iconEnergy;

        [Header("Sesler")]
        public AudioClip[] diceThrow;
        public AudioClip diceShuffle;
        public AudioClip[] cardPlace;
        public AudioClip[] cardSlide;
        public AudioClip[] chips;
    }
}
