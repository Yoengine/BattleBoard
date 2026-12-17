# Asset Listesi ve Lisanslar

Oyunun tüm dosyaları `Assets/Assets/` altında. `~` ile biten klasörleri Unity içe aktarmaz.

## Klasörler
| Klasör | İçerik |
|---|---|
| `Art/Dice/` | Kahraman zar atlasları (`dice_atlas_*.png`) ve testlerde kullanılan eski 6 sembollü `dice_face_atlas.png` |
| `Art/Dice/Source~/` | `dice.blend`, `gold_dice.blend` (3D zar modelleri) ve önizlemeleri. **Blender gerekiyor** (aşağıya bakın) |
| `Art/Cards/` | Kart arkası ve 4 renk çerçevesi (beyaz, yeşil, kırmızı, mavi; `Tools~/gen_card_frames.py`) |
| `Art/Board/` | Oyuncu panosu (1720x1024), kahraman pano görselleri, kahraman masa zeminleri, masa keçesi, ahşap kenar |
| `Art/Icons/` | Durum efekti ve token ikonları (`Tools~/gen_token_icons.py`), ekran düğmesi ikonları (256px, şeffaf) |
| `Art/UI/` | Menü ve oyun içi panel/düğme çerçeveleri (`Tools~/gen_menu_frames.py`) |
| `Art/Fonts/` | Zar Gotik yazı tipi (Germania One'dan türetildi, OFL) |
| `Audio/SFX/` | Kenney sesleri (zar atma, kart koyma/kaydırma, fiş) ve sentezlenmiş efektler (tıklama, sıra uyarısı, vuruş, iyileşme, yetenek, token, kazanma/kaybetme) |
| `Audio/Music/` | Sentezlenmiş menü ve maç müziği (döngü) |
| `Materials/ Scenes/ Scripts/ Tests/ Data/` | Malzemeler, sahneler, kod, testler, GameAssets |
| `Tools~/gen_placeholders.py` | Yer tutucu görselleri yeniden üretir: `python gen_placeholders.py <Assets/Assets yolu>` |

## Kart düzeni (750x1050 px, poker oranı)
| Alan | Piksel (x0, y0, x1, y1) |
|---|---|
| Kart adı | 60, 40, 690, 130 |
| **Görsel penceresi (şeffaf)** | 60, 150, 690, 600 → kart görselleri **630x450** olmalı (sonradan eklenecek) |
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
| Kenney Boardgame Pack (sesler) | kenney.nl | CC0 (`Audio/SFX/LICENSE_Kenney.txt`) |
| Kart arkası, çerçeveler, panel, ikonlar, masa dokusu | Bu proje için üretildi (`Tools~/gen_placeholders.py`) | Projeye ait |
| Zar Gotik yazı tipi (Germania One, ğĞşŞ eklendi) | Google Fonts | OFL (`Art/Fonts/ZarGotik-OFL.txt`) |
| Kahraman pano görselleri (`Art/Board/board_art_kara_buyucu.png`, `board_art_adalet_sovalyesi.png`, `board_art_col_tuccari.png`) | Kullanıcı tarafından ComfyUI (Krea 2 modeli) ile üretildi; Unity'de kırpıldı | **YZ ile üretilmiştir** (ComfyUI, Krea 2) |
| Sentezlenmiş efektler ve müzik (`Audio/SFX/ui_click`, `turn_alert`, `hit`, `hit_big`, `heal`, `ability`, `token_gain`, `token_spend`, `match_win`, `match_lose`; `Audio/Music/music_menu`, `music_match`) | Bu proje için kodla sentezlendi (`Tools~/gen_audio.py`, NumPy/SciPy; hazır örnek ya da kayıt kullanılmadı). Üretim kodunu Claude Code yazdı | Projeye ait; **YZ ile üretilmiştir** (Claude Code), 4.7 ve Ek E'de beyan edilir |
| Unity MCP (`com.coplaydev.unity-mcp`) | github.com/CoplayDev/unity-mcp | MIT (yalnızca editör aracı, oyuna girmez) |

## Kurallar
- CC0 / OFL / bu projede üretilmiş asset kullanılır. YZ ile üretilen görsel ve sesler serbesttir (BIM427 Bölüm 7, düzey 3: beyanla serbest kullanım); her biri bu tabloda araç adıyla ve "YZ ile üretilmiştir" notuyla listelenir, Oyun Dokümanı'nın 4.7 bölümünde ve Ek E'de de beyan edilir.
- Telifli içerik (ör. ticari oyunlardan alınmış dosyalar) projeye eklenmez.
- Yeni asset eklerken bu tabloya kaynak ve lisans satırı eklenir.

## Eksik (sonradan eklenecek)
Müzik (menü + oyun içi), SFX (vuruş/hasar, iyileşme, UI tıklama, kazanma/kaybetme), UI paketi, Türkçe karakter destekli font (OFL), kahraman portreleri, kart görselleri, logo, menü arka planı.
