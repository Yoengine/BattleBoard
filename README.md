# Zar Düellosu

Özgün, 1v1 zar + kart düello oyunu. Masa üstü (tabletop) görünümlü 3D sahne, fizikle atılan zarlar.
Unity 6000.3.20f1, URP.

## Oynanış
- 2 oyuncu, 30 can. Oyun başında her oyuncu bir **kahraman** seçer (bilgisayara karşı modda bilgisayar farklı bir kahraman alır).
- Enerji yalnızca elden kart **feda ederek** kazanılır (+1). Aynı aşamada ve enerji harcanmadan önce **Fedayı Geri Al** ile son feda geri alınabilir (son yapılan ilk geri alınır).
- Tur: Gelir → Kart Oynama → Zar Atma (5 zar, 3 atış, istediğin zarı tut) → Saldırı → Savunma → Kart Oynama (2)
- Zar kombinasyonları (üçlü, dörtlü, ful, küçük/büyük seri…) kahraman yeteneklerini tetikler.
- Savunma: 3 zar; her Kalkan 2 hasar engeller, her Kılıç 1 hasar yansıtır.
- Durum efektleri: Zehir, Sersemletme, Kalkan.
- Modlar: aynı bilgisayarda 2 kişi (hotseat) ve basit bilgisayar rakibi.

## Kahramanlar
Her kahramanın 6 yeteneği ve destesine eklenen 2 özel kartı var.

| Kahraman | Tarz | Özel kartlar |
|---|---|---|
| Sınır Bekçisi | Dengeli / savunmacı: kalkan, şifa, her şeyden biraz | Bekçi Yemini, Sağlam Duruş |
| Kızıl Akıncı | Saldırgan: Kılıç ve Şimşek ile yüksek hasar, savunması zayıf | Savaş Narası, Hücum Emri |
| Bataklık Cadısı | Zehir ve sersemletme ile yıpratma (Kurukafa, Yıldız) | Zehir Kazanı, Kara Büyü |

Denge testi (`HeroTests.Balance_EveryHeroPair_WinRatesNotExtreme`) her kahraman çiftini bilgisayar vs bilgisayar 60 maç oynatır ve kazanma oranlarını log'a yazar (son ölçüm %33–%62).

## Masa düzeni
Masa ortadan altın çizgili bir şeritle ikiye ayrılır; zar tepsisi şeridin ortasındadır. Her oyuncunun kendi yarısında
dikdörtgen bir oyuncu panosu (portre, can, enerji, yetenekler, durum efektleri) ve yanında deste / atılan kart yuvaları
bulunur. 1. oyuncu kameraya yakın yarıda, 2. oyuncu karşı yarıdadır. Yeteneğe panonun üzerine tıklanarak saldırılır.
Konumlar `Game/Table/BoardLayout.cs` içinde tek yerde tanımlıdır.

## Proje yapısı
| Yol | İçerik |
|---|---|
| `Assets/Assets/Scripts/Core` | Oyun kuralları (Unity'den bağımsız): zar, kombinasyon, tur yöneticisi, kartlar, YZ |
| `Assets/Assets/Scripts/Game` | Masa sahnesi ve düzeni (`Table/`), fizik zarlar, HUD, ana menü, kahraman seçimi, bilgisayar rakibi |
| `Assets/Assets/Scripts/Editor` | `ZarDuello > Asset ve Sahneleri Kur` menüsü |
| `Assets/Assets/Tests/Editor` | EditMode testleri |
| `Assets/Assets/ASSETS.md` | Asset listesi ve lisanslar |

## Çalıştırma
1. Unity'de `ZarDuello > Asset ve Sahneleri Kur` (malzemeleri, GameAssets'i ve sahneleri yeniden üretir).
2. `Assets/Assets/Scenes/AnaMenu.unity` sahnesini açıp Play.
3. Testler: Window > General > Test Runner > EditMode.
4. Windows build: File > Build Profiles > Windows, çıktı `Builds/Windows/ZarDuellosu.exe` (git'e girmez).
   Hazır build'i çalıştırmak için `Builds/Windows/ZarDuellosu.exe` dosyasını açın (klasördeki diğer dosyalarla birlikte kopyalanmalıdır).

## Kurallar
- Yalnızca CC0 / OFL / projede üretilmiş asset; YZ ile üretilmiş görsel/ses yok.
- Özellik dalları ile çalışılır; YZ destekli her commit `AI-assisted: Claude Code` satırıyla biter.
