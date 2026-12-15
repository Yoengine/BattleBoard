# Asset Listesi ve Lisanslar

Oyunun tüm dosyaları `Assets/Assets/` altında. `~` ile biten klasörleri Unity içe aktarmaz.

## Klasörler
| Klasör | İçerik |
|---|---|
| `Art/Dice/` | `dice_face_atlas.png`: 6 sembollü zar yüzü dokusu (3x2 ızgara, yüz başına 512px) |
| `Art/Dice/Source~/` | `dice.blend`, `gold_dice.blend` (3D zar modelleri) ve önizlemeleri. **Blender gerekiyor** (aşağıya bakın) |
| `Art/Cards/` | Kart arkası, 4 çerçeve (saldırı, savunma, yardımcı, geliştirme) ve düzen kılavuzu |
| `Art/Board/` | Oyuncu paneli (2048x1024), masa keçesi (döşenebilir), ahşap kenar |
| `Art/Icons/` | Zar sembolleri ve durum efekti ikonları (256px, şeffaf) |
| `Art/Kenney/` | Kenney Boardgame Pack: kart, zar yüzü, fiş, piyon PNG'leri |
| `Audio/SFX/` | Kenney sesleri: zar atma, kart koyma/kaydırma, fiş |
| `Audio/Music/` | (boş) |
| `Materials/ Prefabs/ Scenes/ Scripts/ Data/` | (boş, kod aşaması için hazır) |
| `Tools~/gen_placeholders.py` | Yer tutucu görselleri yeniden üretir: `python gen_placeholders.py <Assets/Assets yolu>` |

## Kart düzeni (750x1050 px, poker oranı)
| Alan | Piksel (x0, y0, x1, y1) |
|---|---|
| Kart adı | 60, 40, 690, 130 |
| **Görsel penceresi (şeffaf)** | 60, 150, 690, 600 → kart görselleri **630x450** olmalı (sonradan eklenecek, YZ ile üretilmeyecek) |
| Tip şeridi | 140, 612, 610, 662 |
| Etki metni | 60, 675, 690, 990 |
| Maliyet rozeti | 10, 10, 120, 120 |

## Zar sembolleri (yüz 1–6)
1 Kılıç · 2 Kalkan · 3 Kalp · 4 Yıldız · 5 Şimşek · 6 Kurukafa

Durum efektleri: Zehir (damla) · Sersemletme (spiral) · Kalkan · Enerji (elmas)

## 3D zar modeli (.blend)
Unity `.blend` dosyasını yalnızca bilgisayarda **Blender** kuruluysa açabilir.
1. Blender'ı kurun (ücretsiz, blender.org).
2. `Source~` içindeki `.blend` dosyasını Blender'da açın → File > Export > FBX → `Art/Dice/dice.fbx` olarak kaydedin.
   (Alternatif: `.blend` dosyasını doğrudan `Art/Dice/` içine taşıyın, Unity Blender ile kendisi dönüştürür.)

Blender olmadan da çalışılabilir: Unity küpü + `dice_face_atlas.png`.

## Lisanslar
| Asset | Kaynak | Lisans |
|---|---|---|
| Zar modelleri (`dice.blend`, `gold_dice.blend`) | OpenGameArt: "Dice" ve "Simple Dice" | CC0 |
| Kenney Boardgame Pack (görseller + sesler) | kenney.nl | CC0 (`Art/Kenney/LICENSE_Kenney.txt`) |
| Kart arkası, çerçeveler, panel, ikonlar, masa dokusu | Bu proje için üretildi (`Tools~/gen_placeholders.py`) | Projeye ait |
| Unity MCP (`com.coplaydev.unity-mcp`) | github.com/CoplayDev/unity-mcp | MIT (yalnızca editör aracı, oyuna girmez) |

## Kurallar
- Yalnızca CC0 / OFL / bu projede elle üretilmiş asset kullanılır. YZ ile üretilmiş görsel/ses kullanılmaz.
- Telifli içerik (ör. ticari oyunlardan alınmış dosyalar) projeye eklenmez.
- Yeni asset eklerken bu tabloya kaynak ve lisans satırı eklenir.

## Eksik (sonradan eklenecek)
Müzik (menü + oyun içi), SFX (vuruş/hasar, iyileşme, UI tıklama, kazanma/kaybetme), UI paketi, Türkçe karakter destekli font (OFL), kahraman portreleri, kart görselleri, logo, menü arka planı.
