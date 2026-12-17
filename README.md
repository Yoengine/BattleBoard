# Battle Board

Özgün, 1v1 zar + kart düello oyunu. Masa üstü (tabletop) görünümlü 3D sahne, fizikle atılan zarlar.
Unity 6000.3.20f1, URP.

## Oynanış
- 2 oyuncu, 30 can. Oyun başında her oyuncu bir **kahraman** seçer (bilgisayara karşı modda bilgisayar farklı bir kahraman alır).
- Enerji yalnızca elden kart **feda ederek** kazanılır (çoğu kart +1, Değerli Ganimet +2). Enerji kalıcı değildir:
  kart oynanınca artan enerji ve bir sonraki aşamaya geçince kullanılmayan enerji yok olur.
  Aynı aşamada ve enerji harcanmadan önce **Fedayı Geri Al** ile son feda geri alınabilir (son yapılan ilk geri alınır).
- Deste: her kahramanda aynı olan 18 **ortak kart** + kahramanın 2 **özel kartı** (20 kart).
- Tur: **Pre → Income → Main 1 → Battle → Defence → Main 2 → End** (ayrıntılar aşağıda).
- Zar kombinasyonları (üçlü, dörtlü, ful, küçük/büyük seri…) kahraman yeteneklerini tetikler.
- Savunma: 3 zar; her Kalkan 2 hasar engeller, her Kılıç 1 hasar yansıtır.
- Elde kart sınırı yok; el limiti (varsayılan 5, kahraman özel limit verebilir) yalnızca Income'da kaç kart çekileceğini belirler.
- Durum efektleri: Zehir, Sersemletme, Kalkan.
- Modlar: aynı bilgisayarda 2 kişi (hotseat) ve basit bilgisayar rakibi.

## Tur ve aşamalar
Sırası gelen oyuncu **aktif**, diğeri **pasif** oyuncudur.

| Aşama | Ne olur |
|---|---|
| Pre | Tur başı efektleri (ör. zehir). Efekt yoksa hemen geçilir. |
| Income | Aktif oyuncu eli el limitine ulaşana kadar kart çeker (enerji kazanılmaz). |
| Main 1 | Main 1 kartları oynanır, kart feda edilir. |
| Battle | Zar at → (Battle kartları) → yetenek seç. Yetenek bekler, **tepki penceresi** açılır. |
| Defence | Pasif savunma zarı atar → **tepki penceresi** → pasife son kez "Savunma kartı oynayacak mısın?" → savunma ve hasar uygulanır. |
| Main 2 | Main 2 kartları oynanır, kart feda edilir, tur bitirilir. |
| End | Tur sonu efektleri; sıra rakibe geçer. |

Rakibi hedeflemeyen yetenekte (ör. yalnızca iyileştirme) Defence atlanır; savunulamaz yetenekte savunma zarı atılmaz.

**Tepki penceresi** (`Core/ResponseWindow.cs`): söz sahibine "Kart oynamak istiyor musun?" diye sorulur, cevap *Kart Oyna* ya da *Pas*'tır.
- Battle: söz pasiften başlar. Kim oynarsa oynasın soru sonunda pasife döner; pasif pas deyince pencere kapanır ve yetenek uygulanır.
- Defence: söz aktiften başlar. Pasif en az bir kez söz aldıktan sonra aktif pas derse (ya da aktif pas → pasif pas olursa) pencere kapanır.
  Ardından yalnızca pasife "Savunma kartı oynayacak mısın?" diye sorulur; kart oynarsa soru tekrarlanır, pas deyince savunma uygulanır.

**Kart renkleri** (`CardColor`): kartın ne zaman oynanabileceğini rengi belirler.

| Renk | Etiket | Kim / ne zaman | Kartlar |
|---|---|---|---|
| 🟢 Yeşil | ANA | Aktif oyuncu, Main 1 ve Main 2 | Bilge Kitabı, Hızlı Düşünce, Arınma, Lanet Aktarımı, Bekçi Yemini, Hücum Emri, Zehir Kazanı, Kara Büyü |
| 🔵 Mavi | SAVAŞ | Aktif oyuncu, Battle ve Defence (zar atarken ve tepki sırasında) | Usta Eli, Ayna Zar, Savaş Narası |
| 🔴 Kırmızı | SAVUNMA | Battle ve Defence'ta aktif oyuncu, ayrıca pasif oyuncu tepki olarak | Kader Değiştir, Zar Büyüsü, İnce Ayar, Sarsıntı, Sağlam Duruş |
| ⚪ Beyaz | ÖZEL | Sabit kuralı yok, kartta ne yazıyorsa; sınırları genelde kırmızıya benzer | Değerli Ganimet, Demir Kalkan, Küçük Kalkan, Koruyucu Muska |

**Ortak kartlar** (her destede; adet × kart, maliyet):

| Kart | Adet | Renk | Enerji | Etki |
|---|---|---|---|---|
| Kader Değiştir | 1 | Kırmızı | 3 | 2 zarı dilediğin yüze çevir. |
| Zar Büyüsü | 1 | Kırmızı | 2 | 1 zarı dilediğin yüze çevir. |
| Değerli Ganimet | 2 | Beyaz | – | Oynanmaz; feda edilince 2 enerji verir. |
| Usta Eli | 2 | Mavi | 1 | Kendi zarlarından birini dilediğin yüze çevir. |
| İnce Ayar | 2 | Kırmızı | 1 | Bir zarın değerini 1 artır ya da azalt (1'in altı, 6'nın üstü olmaz). |
| Ayna Zar | 1 | Mavi | 1 | Kendi zarlarından birini başka bir zarınla aynı yap. |
| Bilge Kitabı | 1 | Yeşil | 2 | 3 kart çek. |
| Hızlı Düşünce | 1 | Yeşil | 1 | 2 kart çek. |
| Sarsıntı | 1 | Kırmızı | 1 | Rakibe zarlarından birini yeniden attır. |
| Demir Kalkan | 1 | Beyaz | 1 | Saldırıya uğrarken: 6 hasar engelle. |
| Küçük Kalkan | 1 | Beyaz | 0 | Saldırıya uğrarken: 2 hasar engelle. |
| Koruyucu Muska | 1 | Beyaz | 0 | Bir durum efektini kaldır ya da sana verilmek üzere olan efekti engelle. |
| Arınma | 2 | Yeşil | 0 | Sende ya da rakipte bir durum efektini kaldır. |
| Lanet Aktarımı | 1 | Yeşil | 1 | Bir durum efektini bir oyuncudan alıp diğerine ver. |

Zar kartları o anki zarlara etki eder: Battle'da saldırı zarları, Defence'ta (savunma zarı atıldıktan sonra) savunma zarları.
Battle tepkisinde zarlar değişirse bekleyen yetenek yeniden hesaplanır; şartı artık sağlanmıyorsa boşa gider.
Hedef seçtiren kartlarda oyna'ya basınca seçim paneli açılır (zar, yüz, ±1, örnek zar ya da oyuncu ve efekt).

Hasar engelleyen kartları yalnızca saldırıya uğrayan oyuncu oynayabilir. Renk içeride `CardTiming` bayraklarına çevrilir
(Main1, Main2, Battle, ResponseOwnTurn, ResponseFoeTurn); kart oynanamadığında arayüz nerede oynanabildiğini söyler.

## Kahramanlar
Her kahramanın yetenekleri ve destesine eklenen 2 özel kartı var.

| Kahraman | Tarz | Özel kartlar |
|---|---|---|
| Sınır Bekçisi | Dengeli / savunmacı: kalkan, şifa, her şeyden biraz | Bekçi Yemini, Sağlam Duruş |
| Adalet Şövalyesi | Saldırgan, **kendi zarı** ile: savunma zarı atılamayan vuruşlar, art arda atak | Savaş Narası, Hücum Emri |
| Bataklık Cadısı | Zehir ve sersemletme ile yıpratma (Kurukafa, Yıldız) | Zehir Kazanı, Kara Büyü |

**Kahramana özel zar** (`HeroDice`): her sayının bir sembolü var: 1-2-3 → A, 4-5 → B, 6 → C. Zarın üstünde
sayı da yazar; seriler sayıyla kontrol edilir (Küçük Seri = 4 sıralı sayı, Büyük Seri = 5 sıralı sayı).
Kendi zarı olan kahramanın bir **savunma yeteneği** de olur: Defence'ta attığı 3 zarın sonucunu o belirler.
Diğer kahramanlar şimdilik eski 6 yüzlü zarı (Kalkan 2 engel, Kılıç 1 yansıtma) kullanıyor.

Adalet Şövalyesi (zar: 1-3 Kılıç, 4-5 Kalp, 6 Şimşek):

| Yetenek | Şart | Etki |
|---|---|---|
| Kanlı Kesik | 2 Kılıç + 2 Şimşek | 4 hasar; rakip savunma zarı atamaz (savunma kartı oynayabilir) |
| Savaş Borusu | 3 Kılıç + 2 Şimşek | 3 zar atılır; en az biri 5 ya da 6 ise saldırıdan sonra yeni atak |
| Yara Sarma | 3 / 4 / 5 Kalp | 3 / 4 / 6 can; 4 zar aynı sembolse kendi üzerindeki bir efekti kaldırır |
| Akın | Küçük Seri | 7 hasar |
| Kızıl Fırtına | Büyük Seri | 11 hasar |
| Öfke Seli | 4 Şimşek | 5 hasar; savunma zarı atılamaz; yeni atak |
| Kızıl Kıyamet | 5 Şimşek | 17 hasar; savunma zarı atılamaz |
| Diriliş (savunma) | 3 zar | Her Kalp için 4 can |

**Yeni atak**: saldırı (ve Defence) bitince aynı turda Battle baştan başlar, zarlar 3 atış hakkıyla yeniden atılır. Sınırı yoktur.

## Masa düzeni
Masa ortadan altın çizgili bir şeritle ikiye ayrılır; zar tepsisi şeridin ortasındadır. Her oyuncunun kendi yarısında
dikdörtgen bir oyuncu panosu (portre, can, enerji, yetenekler, durum efektleri) ve yanında deste / atılan kart yuvaları
bulunur. 1. oyuncu kameraya yakın yarıda, 2. oyuncu karşı yarıdadır. Yeteneğe panonun üzerine tıklanarak saldırılır.
Konumlar `Game/Table/BoardLayout.cs` içinde tek yerde tanımlıdır.

## Proje yapısı
| Yol | İçerik |
|---|---|
| `Assets/Assets/Scripts/Core` | Oyun kuralları (Unity'den bağımsız): zar, kombinasyon, tur ve aşamalar, tepki penceresi, kartlar, YZ |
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
- CC0 / OFL / projede üretilmiş asset; YZ ile üretilen görseller beyanla serbest (ders kuralı, düzey 3) ve `ASSETS.md`'de araç adıyla "YZ ile üretilmiştir" diye listelenir.
- Özellik dalları ile çalışılır; YZ destekli her commit `AI-assisted: Claude Code` satırıyla biter.
