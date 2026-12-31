# Karakterlerini 3D yapmak

Oyunda şu an benim yaptığım geçici goriller var. Kendi çizimlerinden yaptığın model dosyasını doğru adla klasöre koyunca oyun onu kullanır, kod değişmez.

Önce **tek karakterle** dene (Rocker). O oyunda düzgün yürüyünce diğer beşini yap.

## 1. Tam boy görsel hazırla

Portreler yalnızca omuzdan yukarısını gösteriyor. Model sitesi görmediği yeri uydurur, bu yüzden önce **tam boy, önden, kolları hafif açık** bir görsel gerekir. Portreyi bir görsel yapay zekâsına (Gemini, ChatGPT vb.) yükle ve şunu yaz, sondaki tarifi karaktere göre değiştir:

> Full body character sheet of this exact character, same face and same stylized cartoon 3D look. Standing in a relaxed A-pose, arms away from the body, legs slightly apart, hands empty and open, front view, whole body visible from head to feet, plain light grey background, even soft lighting, no shadows, no props, no frame. Stocky gorilla proportions: big head, wide shoulders, short legs. **[TARİF]**

| Karakter | Dosya adı | Tarif |
|---|---|---|
| Rocker | `Rocker.fbx` | brown swept-back hair and beard, angry face, black sleeveless leather biker vest, silver chain necklace, tattooed arms, black jeans, boots |
| Hawaii | `Hawaii.fbx` | friendly smile, big round belly, yellow party hat, hibiscus Hawaiian shirt in teal, red and yellow, beige shorts, bare feet |
| Dede | `Dede.fbx` | long white hair and long white beard, stern face, navy blue suit, white shirt, dark red tie, black shoes |
| Tuggo | `Tuggo.fbx` | shaggy off-white fur, grumpy face, teal vest with orange and yellow patches, brown trousers |
| Pilot | `Pilot.fbx` | brown leather aviator cap with goggles on the forehead, brown leather flight jacket with a compass emblem on the arm, khaki trousers, boots |
| Profesör | `Profesor.fbx` | orange orangutan fur and beard, small round glasses, olive tweed jacket over a cream turtleneck, brass gear brooch, brown trousers |

Dede'nin elindeki kart ve fişler görselde olmasın. Eldeki eşya iskeleti bozar.

## 2. Modele çevir

Meshy ya da Tripo'da **Image to 3D** bölümüne tam boy görseli yükle.

- Duruş seçeneği varsa **A-pose**, simetri açık
- Üçgen sayısı **20.000-40.000**
- Doku **2K**

Sonucu çevirip bak: kollar gövdeye, bacaklar birbirine yapışmışsa yeniden üret. Yapışık model yürürken yırtılır.

## 3. İskelet ekle

Kolların ve bacakların oynaması için iskelet şart. İki yol var:

- Sitenin kendi **Rig / Animate** bölümü: insansı (humanoid) seç, eklem noktalarını yerleştir, FBX indir.
- **mixamo.com** (Adobe, ücretsiz hesap): modeli yükle, çene, bilek, dirsek, diz ve kasık noktalarını işaretle. Herhangi bir duruşla **FBX for Unity, With Skin** olarak indir.

Hazır yürüyüş animasyonu gerekmez, yürümeyi oyun kendisi yapıyor.

## 4. Oyuna koy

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

Steam, oyunda oyuncunun gördüğü yapay zekâ üretimi içeriği başvuru formunda bildirmeni istiyor. Bu modeller de buna girer. ([Steamworks formu](https://partner.steamgames.com/doc/gettingstarted/contentsurvey))
