using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ZarDuello.Game
{
    /// <summary>Ana menü: arka planda yavaşça dönen masa, oyun modu seçimi, kurallar ve çıkış.</summary>
    public sealed class MainMenuBootstrap : MonoBehaviour
    {
        [SerializeField] private GameAssets assets;

        private Camera _cam;
        private InputField _p1, _p2;
        private GameObject _rules;
        private HeroSelectView _heroSelect;
        private float _angle;

        private void Awake()
        {
            if (assets == null)
            {
                Debug.LogError("[ZarDuello] MainMenuBootstrap: GameAssets atanmamış.");
                enabled = false;
                return;
            }
#if UNITY_EDITOR
            Application.runInBackground = true;
#endif
            var table = TableBuilder.Build(assets);
            var tray = DiceTray.Create(table, assets, Vector3.zero, BoardLayout.TraySize, 0.62f, 5);
            for (int i = 0; i < tray.Dice.Count; i++)
                tray.Dice[i].SetFaceImmediate((Core.DiceFace)(i + 1), tray.SlotPosition(i));
            _cam = Camera.main;
            BuildUi();
        }

        private void BuildUi()
        {
            var canvas = Ui.CreateCanvas("Menü").transform;

            var title = Ui.Text("Başlık", canvas, "ZAR DÜELLOSU", 110, Ui.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Anchor(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(1400, 140));
            title.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
            var sub = Ui.Text("Alt Başlık", canvas, "Zar at, kart oyna, rakibini alt et", 34, Color.white);
            sub.rectTransform.Anchor(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -200), new Vector2(1200, 50));
            sub.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);

            var panel = Ui.Image("Panel", canvas, Ui.Dark);
            panel.rectTransform.Anchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(620, 560));
            panel.gameObject.AddComponent<Outline>().effectColor = Ui.Gold;
            var p = panel.transform;

            _p1 = NameField(p, "1. Oyuncu adı", GameSession.Player1Name, 30);
            _p2 = NameField(p, "2. Oyuncu adı", GameSession.Player2Name, 110);

            var hotseat = Ui.Button("İki Kişi", p, "İki Kişi (Aynı Bilgisayar)", () => StartGame(GameMode.Hotseat), 30);
            hotseat.GetComponent<RectTransform>().PlaceTopLeft(40, 200, 540, 70);
            var cpu = Ui.Button("Bilgisayara Karşı", p, "Bilgisayara Karşı", () => StartGame(GameMode.VsComputer), 30);
            cpu.GetComponent<RectTransform>().PlaceTopLeft(40, 285, 540, 70);
            var rules = Ui.Button("Nasıl Oynanır", p, "Nasıl Oynanır?", ToggleRules, 26);
            rules.GetComponent<RectTransform>().PlaceTopLeft(40, 370, 540, 60);
            var quit = Ui.Button("Çıkış", p, "Çıkış", Quit, 26);
            quit.GetComponent<RectTransform>().PlaceTopLeft(40, 445, 540, 60);

            BuildRules(canvas);
            _heroSelect = new HeroSelectView(canvas, null);
            ApplyMenuFont(canvas);
            ScreenControls.Create(canvas, assets);
        }

        /// <summary>
        /// Ana ekranın başlık ve düğmelerinde piksel gotik yazı tipi (Jacquard 12, OFL).
        /// Uzun metinler (kurallar, yetenek listeleri, ad kutuları) okunaklı kalsın diye eski yazı tipinde kalır.
        /// </summary>
        private void ApplyMenuFont(Transform canvas)
        {
            if (assets.menuFont == null) return;
            foreach (var t in canvas.GetComponentsInChildren<Text>(true))
            {
                if (t.name == "Metin" || t.name == "Yetenekler" || t.GetComponentInParent<InputField>() != null) continue;
                t.font = assets.menuFont;
                t.fontStyle = FontStyle.Normal; // piksel yazı tipinde yapay kalınlık bulanıklaştırır
            }
        }

        private static InputField NameField(Transform parent, string label, string value, float y)
        {
            var l = Ui.Text("Etiket", parent, label, 22, Ui.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            l.rectTransform.PlaceTopLeft(40, y, 540, 28);
            var bg = Ui.Image("Ad Alanı", parent, new Color(0.95f, 0.92f, 0.85f));
            bg.rectTransform.PlaceTopLeft(40, y + 30, 540, 44);
            var text = Ui.Text("Metin", bg.transform, "", 24, Ui.Ink, TextAnchor.MiddleLeft);
            text.resizeTextForBestFit = false;
            text.supportRichText = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.rectTransform.Stretch();
            text.rectTransform.offsetMin = new Vector2(12, 2);
            text.rectTransform.offsetMax = new Vector2(-12, -2);
            var field = bg.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.characterLimit = 16;
            field.text = value;
            return field;
        }

        private void BuildRules(Transform canvas)
        {
            var bg = Ui.Image("Kurallar", canvas, new Color(0.03f, 0.03f, 0.05f, 0.95f));
            bg.rectTransform.Stretch();
            _rules = bg.gameObject;
            var box = Ui.Image("Kutu", bg.transform, Ui.Dark);
            box.rectTransform.Anchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 900));
            box.gameObject.AddComponent<Outline>().effectColor = Ui.Gold;
            var t = Ui.Text("Başlık", box.transform, "NASIL OYNANIR", 48, Ui.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.PlaceTopLeft(20, 20, 1260, 60);
            var body = Ui.Text("Metin", box.transform, RulesText, 26, Color.white, TextAnchor.UpperLeft);
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 16;
            body.rectTransform.PlaceTopLeft(50, 100, 1200, 690);
            var close = Ui.Button("Kapat", box.transform, "Kapat", ToggleRules, 28);
            close.GetComponent<RectTransform>().PlaceTopLeft(500, 810, 300, 64);
            _rules.SetActive(false);
        }

        private const string RulesText =
            "Amaç: Rakibinin canını (30) sıfıra indir.\n\n" +
            "Tur akışı (sırası gelen AKTİF, diğeri PASİF oyuncu):\n" +
            "• Ön Faz: Tur başı efektleri (ör. zehir) uygulanır.\n" +
            "• Açılış Fazı: Elin 5 karta (kahramanın el limitine) tamamlanır.\n" +
            "• 1. Ana Faz: Kart oyna ya da enerji için kart FEDA et (+1 enerji; Değerli Ganimet +2).\n" +
            "• Saldırı Fazı: 5 zar, 3 atış; zar tutmak için tıkla. Sonra bir yetenek seç.\n" +
            "   Tepki: Pasif oyuncu kart oynayabilir; oynarsa aktife sorulur, soru pasife döner.\n" +
            "   Pasif pas geçince yetenek uygulanır.\n" +
            "• Savunma Fazı: Pasif 3 savunma zarı atar (Kalkan 2 engel, Kılıç 1 yansıtma).\n" +
            "   Tepki: Önce aktife sorulur; pasif söz aldıktan sonra aktif pas geçince pencere kapanır.\n" +
            "   Sonra pasife son kez \"Savunma kartı oynayacak mısın?\" diye sorulur, ardından savunma uygulanır.\n" +
            "• 2. Ana Faz: Kart oyna ya da feda et, sonra turu bitir.\n" +
            "• Son Faz: Tur sonu efektleri; sıra rakibe geçer.\n\n" +
            "Kombinasyonlar: Üçlü, Dörtlü, Beşli, Ful, Küçük Seri (ardışık 4), Büyük Seri (ardışık 5).\n" +
            "Zar yüzleri: 1 Kılıç, 2 Kalkan, 3 Kalp, 4 Yıldız, 5 Şimşek, 6 Kurukafa.\n" +
            "Kendi zarı olan kahraman (ör. Kızıl Akıncı): 1-3 A, 4-5 B, 6 C sembolü; seriler sayıyla. Savunmasını kendi yeteneği belirler.\n\n" +
            "Durum efektleri:\n" +
            "• Zehir: Tur başında yığın kadar hasar (kalkanı deler), her tur 1 azalır.\n" +
            "• Sersemletme: Sonraki zar aşamasında 1 atış hakkın eksik olur.\n" +
            "• Kalkan: Gelen hasarı yığın kadar emer.\n\n" +
            "Kart renkleri: Yeşil = aktif oyuncu, 1. Ana Faz ve 2. Ana Faz. Mavi = aktif oyuncu, Saldırı Fazı ve Savunma Fazı.\n" +
            "Kırmızı = Saldırı Fazı ve Savunma Fazında aktif ya da pasif (tepki olarak) oyuncu.\n" +
            "Beyaz = kartta ne yazıyorsa (ör. Değerli Ganimet oynanmaz, yalnızca feda edilir).\n" +
            "Enerji kalıcı değil: kart oynayınca artan enerji, aşama değişince kullanılmayan enerji yok olur.\n" +
            "Zar kartları Saldırı Fazında saldırı, Savunma Fazında savunma zarlarını değiştirir; şartı bozulan yetenek boşa gider.";

        private void ToggleRules() => _rules.SetActive(!_rules.activeSelf);

        /// <summary>Mod seçilince önce kahraman seçim ekranı açılır; seçim bitince oyun sahnesi yüklenir.</summary>
        private void StartGame(GameMode mode)
        {
            GameSession.Mode = mode;
            GameSession.Player1Name = Clean(_p1.text, "Oyuncu 1");
            GameSession.Player2Name = Clean(_p2.text, "Oyuncu 2");
            string second = mode == GameMode.VsComputer ? "Bilgisayar" : GameSession.Player2Name;
            _heroSelect.Show(mode, GameSession.Player1Name, second, (h1, h2) =>
            {
                GameSession.Player1Hero = h1;
                GameSession.Player2Hero = h2;
                SceneManager.LoadScene(GameSession.GameScene);
            });
        }

        private static string Clean(string s, string fallback) => string.IsNullOrWhiteSpace(s) ? fallback : s.Trim();

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Update()
        {
            if (_cam == null) return;
            _angle += Time.deltaTime * 6f;
            float r = 12f;
            var pos = new Vector3(Mathf.Sin(_angle * Mathf.Deg2Rad) * r, 9f, -Mathf.Cos(_angle * Mathf.Deg2Rad) * r);
            _cam.transform.position = pos;
            _cam.transform.LookAt(Vector3.zero);
        }
    }
}
