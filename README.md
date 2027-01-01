# Showdown Online

Dev bir poker masasında geçen arsa, kart ve blöf oyunu. HTML sürümünün Unity ile yapılmış, 3D ve third person hâli. Hedef: PC / Steam.

![Arsa satın alma](Docs/Onizleme/arsa.jpg)

![Showdown](Docs/Onizleme/showdown.jpg)

![Kartlar ve kareler](Docs/Onizleme/kartlar.jpg)

![Karakterler](Docs/Onizleme/karakterler.jpg)

> Görüntüler oyunun gerçek kodu ve modelleriyle Blender'da çizilmiş önizlemelerdir, Unity ekran görüntüsü değildir.

## Açmak

**Kolay yol (Windows):** [`OYUNU-BASLAT.bat`](OYUNU-BASLAT.bat) dosyasına çift tıkla. Projeyi indirir, Unity 6.3'ü bulur (yoksa sorup kurar) ve oyunu başlatır. Oyunu güncellemek için de aynı dosyayı kullan: Unity'yi kapat, çift tıkla, "En yeni sürüm indirilsin mi?" sorusuna `E` yaz. Unity Hub'da oturum açmış olman gerekir.

**Elle:**

1. **Unity Hub > Installs > Install Editor** ile **Unity 6.3 LTS (6000.3.x)** kur. Başka sürümle açma.
2. Projeyi indir. GitHub'da `claude/great-hamilton-nmnj16` dalını seç, **Code > Download ZIP** de ve klasöre çıkar (ya da GitHub Desktop ile bu dalı çek).
3. **Unity Hub > Projects > Add > Add project from disk** ile klasörü seç ve aç. İlk açılış paketleri indirir ve dosyaları işler, bu yüzden uzun sürer.
4. Oyun sahnesi kendiliğinden açılır. Üstteki **Play** düğmesine bas.

Bir şey ters giderse: üst menüden **Showdown > Projeyi Denetle**. Rapor panoya kopyalanır, sohbete yapıştır. Console penceresinde kırmızı satır varsa onu da ekle.

## Oynamak

| | Klavye / fare | Gamepad |
|---|---|---|
| Zar at, onayla | Boşluk, Enter ya da tıklama | A |
| Seçenekler arasında gez | Ok tuşları | Yön tuşları |
| Kamerayı çevir | Sağ tuş basılı | Sağ çubuk |
| Yaklaş, uzaklaş | Tekerlek, Q / E | |
| Hızlandır | Sol Shift basılı | Sağ tetik |
| Olay listesi | L | |
| Menü | Esc | Start |

2-6 oyuncu; her koltuk insan (aynı bilgisayarda sırayla) ya da bot olabilir.

## Diğer belgeler

- [Karakterler ve onları değiştirmek](Docs/KARAKTERLER.md)
- [HTML sürümünden farklar ve açık kural soruları](Docs/KURALLAR.md)

## Klasörler

| | |
|---|---|
| `Assets/Showdown/Core` | Kurallar ve botlar. Unity'ye bağlı değil, online sürümde sunucuda da çalışabilir. |
| `Assets/Showdown/Game` | Görüntü, kamera, arayüz, ses |
| `Assets/Showdown/Resources` | Modeller, kartlar, kareler, sesler, arayüz stili |
| `Assets/Showdown/Editor` | Showdown menüsü ve karakter modeli ayarları |
| `Tools` | Varlıkları üreten ve oyunu Unity olmadan deneyen araçlar |

Araçlar: `dotnet test Tools/CoreTests` kuralları sınar. `dotnet run --project Tools/Headless -- oyna 6` oyunun gerçek kodunu taklit bir motorda baştan sona oynatır.

Görsellerin tamamı `Tools/Art` içindeki kodla çizilir: `models.py` masa, binalar ve maketler, `characters.py` karakterler, `room.py` oda, `render2d.js` kartlar, kareler ve simgeler, `textures.py` ahşap ve çuha çizgileri. Renkler `materials.json`, arayüz `Assets/Showdown/Resources/UI/showdown.uss` dosyasında. Yazı tipi Grandstander (SIL Open Font License, metni `Resources/Fonts` klasöründe).
