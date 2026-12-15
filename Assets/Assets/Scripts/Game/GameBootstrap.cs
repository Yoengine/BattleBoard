using UnityEngine;

namespace ZarDuello.Game
{
    /// <summary>Oyun sahnesinin giriş noktası: masayı, zarları, HUD'u ve maçı kurar.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private GameAssets assets;

        public GameAssets Assets => assets;
        public GameDirector Director { get; private set; }

        private void Awake()
        {
            if (assets == null)
            {
                Debug.LogError("[ZarDuello] GameBootstrap: GameAssets atanmamış. Menü: ZarDuello > Asset ve Sahneleri Kur");
                enabled = false;
                return;
            }

#if UNITY_EDITOR
            // Editör odakta değilken de zarların fiziği işlesin (MCP ile test için).
            Application.runInBackground = true;
#endif
            var table = TableBuilder.Build(assets);
            var tray = DiceTray.Create(table, assets, new Vector3(0f, 0f, 0f), new Vector2(6.2f, 3.4f), 0.62f, 5);
            Director = gameObject.AddComponent<GameDirector>();
            Director.Init(assets, tray);
        }
    }
}
