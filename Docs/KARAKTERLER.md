# Karakterler

![Altı karakter, önden ve arkadan](Onizleme/karakterler.jpg)

Altı karakter oyunda hazır, bir şey yapman gerekmiyor. Çizim dili: kalın siyah kontur, iki düz ton boya, boyunsuz büyük kafa, dev eller, kısa bacaklar. Oyunda en çok sırtlarını gördüğün için her birinin sırtında kendi işareti var.

| Karakter | Tanıtan özellikler | Sırtında |
|---|---|---|
| Rocker | Dikenli saç, sıkılı dişler, çivili deri yelek, zincir | Şimşek |
| Hawaii | Parti şapkası, göbek, çiçekli gömlek | Dev çiçek |
| Dede | Beyaz yele, uzun sakal, lacivert takım, elinde kartlar | Altın maça |
| Tuggo | Beyaz kürk, alt dişler, yamalı turkuaz yelek | Yamalar |
| Pilot | Deri başlık, dev gözlük, post yakalı ceket | Pusula |
| Profesör | Turuncu kürk, yuvarlak gözlük, tüvit ceket | Dişliler |

## Değiştirmek

Renkler `Tools/Art/materials.json` dosyasında (`toon_` ile başlayanlar; `color` açık ton, `shade` gölge tonu). Şekiller `Tools/Art/characters.py`, kontur kalınlığı ve gölge `Tools/Art/toon.py` ile `Tools/Art/look.json` içinde. Ne istediğini bana söylemen yeter, örneğin "Pilot'un gözlüğü mavi olsun". Kendin denersen sırayla:

```
pip install bpy pillow numpy
python Tools/Art/models.py Pawn_      # modeller
python Tools/Art/portraits.py         # arayüzdeki yuvarlak portreler
python Tools/Unity/generate.py        # Unity malzemeleri
```

Eski portrelerin `Docs/EskiPortreler` klasöründe duruyor.

## Başka bir modelle değiştirmek (isteğe bağlı)

Bir karakteri Meshy ya da Tripo'da yapılmış modelle değiştirmek istersen doğru adla klasöre koyman yeter, kod değişmez. Bu sitelerin modellerinde gerçek kontur ve düz boya olmaz, çizgiler dokuya basılır. Bu yüzden yanlarındaki karakterlerden farklı duracağını bil.

### 1. Tam boy görsel hazırla

Portreler yalnızca omuzdan yukarısını gösteriyor. Model sitesi görmediği yeri uydurur, bu yüzden önce **tam boy, önden, kolları hafif açık** bir görsel gerekir. Portreyi bir görsel yapay zekâsına (Gemini, ChatGPT vb.) yükle ve şunu yaz, sondaki tarifi karaktere göre değiştir:

> Full body character sheet of this exact character. Bold cartoon style: thick black ink outlines, flat two-tone cel shading, no gradients. Standing in a relaxed A-pose, arms away from the body, legs slightly apart, hands empty and open, front view, whole body visible from head to feet, plain light grey background, even soft lighting, no shadows, no props, no frame. Chunky ape proportions: huge head without a neck, giant hands, very short legs, big feet. **[TARİF]**

| Karakter | Dosya adı | Tarif |
|---|---|---|
| Rocker | `Rocker.fbx` | brown swept-back hair and beard, angry face, black sleeveless leather biker vest, silver chain necklace, tattooed arms, black jeans, boots |
| Hawaii | `Hawaii.fbx` | friendly smile, big round belly, yellow party hat, hibiscus Hawaiian shirt in teal, red and yellow, beige shorts, bare feet |
| Dede | `Dede.fbx` | long white hair and long white beard, stern face, navy blue suit, white shirt, dark red tie, black shoes |
| Tuggo | `Tuggo.fbx` | shaggy off-white fur, grumpy face, teal vest with orange and yellow patches, brown trousers |
| Pilot | `Pilot.fbx` | brown leather aviator cap with goggles on the forehead, brown leather flight jacket with a compass emblem on the arm, khaki trousers, boots |
| Profesör | `Profesor.fbx` | orange orangutan fur and beard, small round glasses, olive tweed jacket over a cream turtleneck, brass gear brooch, brown trousers |

Dede'nin elindeki kart ve fişler görselde olmasın. Eldeki eşya iskeleti bozar.

### 2. Modele çevir

Meshy ya da Tripo'da **Image to 3D** bölümüne tam boy görseli yükle.

- Duruş seçeneği varsa **A-pose**, simetri açık
- Üçgen sayısı **20.000-40.000**
- Doku **2K**

Sonucu çevirip bak: kollar gövdeye, bacaklar birbirine yapışmışsa yeniden üret. Yapışık model yürürken yırtılır.

### 3. İskelet ekle

Kolların ve bacakların oynaması için iskelet şart. İki yol var:

- Sitenin kendi **Rig / Animate** bölümü: insansı (humanoid) seç, eklem noktalarını yerleştir, FBX indir.
- **mixamo.com** (Adobe, ücretsiz hesap): modeli yükle, çene, bilek, dirsek, diz ve kasık noktalarını işaretle. Herhangi bir duruşla **FBX for Unity, With Skin** olarak indir.

Hazır yürüyüş animasyonu gerekmez, yürümeyi oyun kendisi yapıyor.

### 4. Oyuna koy

1. Dosyayı `Assets/Showdown/Resources/Characters/` içine tablodaki adla koy.
2. Renk dokusu ayrı geldiyse aynı adla yanına koy: `Rocker.png`. Normal dokusu varsa `Rocker_n.png`.
3. Unity'ye dön, dosyayı kendisi işler. Boy ve malzeme ayarı otomatik.
4. **Showdown > Projeyi Denetle** de. Raporda karakterin yanında "iskeletli" yazmalı.

Model yamuk durursa ya da ters bakarsa raporu ve bir ekran görüntüsünü gönder.

## Steam için lisans

Oyunu satacaksan modelleri **ücretli planda** üret (31 Aralık 2026'da baktım):

- **Meshy:** ücretsiz planda modeller CC BY 4.0, yani oyunda kaynak göstermen gerekir. Kaynak göstermeden, tamamen sana ait model için ücretli plan istiyor. ([fiyatlar](https://docs.meshy.ai/webapp/pricing), [ticari kullanım](https://intercom.help/meshy/en/articles/16102098-can-i-use-meshy-assets-commercially))
- **Tripo:** ücretsiz planın ticari kullanımı kendi sayfalarında bile çelişkili, modeller de herkese açık. Ücretli planlarda ticari hak veriyor. ([fiyatlar](https://www.tripo3d.ai/product-doc/getting-started/pricing-credits))
- Koşullar değişebilir, ödemeden önce sitenin güncel şartlarını oku.

Steam, oyunda oyuncunun gördüğü yapay zekâ üretimi içeriği başvuru formunda bildirmeni istiyor. Oyunun hazır karakterleri, modelleri ve görselleri de yapay zekâyla (Claude) yapıldı, yani başka site kullanmasan da bunu bildirmen gerekir. ([Steamworks formu](https://partner.steamgames.com/doc/gettingstarted/contentsurvey))
