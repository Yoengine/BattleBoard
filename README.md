# Zar Düellosu

Özgün, 1v1 zar + kart düello oyunu. Masa üstü (tabletop) görünümlü 3D sahne, fizikle atılan zarlar.
Unity 6000.3.20f1, URP.

## Oynanış
- 2 oyuncu, 30 can. Enerji yalnızca elden kart **feda ederek** kazanılır (+1).
- Tur: Gelir → Kart Oynama → Zar Atma (5 zar, 3 atış, istediğin zarı tut) → Saldırı → Savunma → Kart Oynama (2)
- Zar kombinasyonları (üçlü, dörtlü, ful, küçük/büyük seri…) kahraman yeteneklerini tetikler.
- Savunma: 3 zar; her Kalkan 2 hasar engeller, her Kılıç 1 hasar yansıtır.
- Durum efektleri: Zehir, Sersemletme, Kalkan.
- Modlar: aynı bilgisayarda 2 kişi (hotseat) ve basit bilgisayar rakibi.

## Proje yapısı
| Yol | İçerik |
|---|---|
| `Assets/Assets/Scripts/Core` | Oyun kuralları (Unity'den bağımsız): zar, kombinasyon, tur yöneticisi, kartlar, YZ |
| `Assets/Assets/Scripts/Game` | Masa sahnesi, fizik zarlar, HUD, ana menü, bilgisayar rakibi |
| `Assets/Assets/Scripts/Editor` | `ZarDuello > Asset ve Sahneleri Kur` menüsü |
| `Assets/Assets/Tests/Editor` | EditMode testleri |
| `Assets/Assets/ASSETS.md` | Asset listesi ve lisanslar |

## Çalıştırma
1. Unity'de `ZarDuello > Asset ve Sahneleri Kur` (malzemeleri, GameAssets'i ve sahneleri yeniden üretir).
2. `Assets/Assets/Scenes/AnaMenu.unity` sahnesini açıp Play.
3. Testler: Window > General > Test Runner > EditMode.
4. Windows build: File > Build Profiles > Windows, çıktı `Builds/Windows/` (git'e girmez).

## Kurallar
- Yalnızca CC0 / OFL / projede üretilmiş asset; YZ ile üretilmiş görsel/ses yok.
- Özellik dalları ile çalışılır; YZ destekli her commit `AI-assisted: Claude Code` satırıyla biter.
