using UnityEngine;

namespace ZarDuello.Game
{
    /// <summary>Oyun sahnesinin giriş noktası: masayı, zarları ve maçı kurar.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private GameAssets assets;

        public GameAssets Assets => assets;
        public DiceTray Tray { get; private set; }

        private void Awake()
        {
            if (assets == null)
            {
                Debug.LogError("[ZarDuello] GameBootstrap: GameAssets atanmamış. Menü: ZarDuello > Asset ve Sahneleri Kur");
                enabled = false;
                return;
            }

            var table = TableBuilder.Build(assets);
            Tray = DiceTray.Create(table, assets, new Vector3(0f, 0f, -0.3f), new Vector2(6.2f, 3.4f), 0.62f, 5);
            gameObject.AddComponent<DiceDebugController>().Init(Tray);
        }
    }
}
