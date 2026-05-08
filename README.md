# MIHVER · PIVOT

Minimalist arcade prototype — a rotating bar whose pivot you reposition with a tap to thread it through scrolling obstacles.

## Çalıştırma

Tek dosyalık, bağımsız bir HTML prototipi. Kurulum gerektirmez.

- En kolay yol: `index.html` dosyasını tarayıcıda aç.
- Yerel sunucu istersen:

```sh
python3 -m http.server 8000
# sonra http://localhost:8000
```

## Kontroller

- **Dokun / Tıkla**: Çubuğun yeni pivot (dönüş merkezi) noktasını ayarlar. Çubuk mevcut açısını koruyarak yeni merkez etrafında dönmeye devam eder.
- **Boşluk / Enter**: Menüden başlat / tekrar oyna.

## Mekanik

- Çubuk uzunluğu ekranın kısa kenarının ~%25'i (70–220 px arası klamplı).
- Başlangıç dönüş hızı 180°/sn; süre geçtikçe hem dönüş hem akış hızı kademeli artar (her 10 sn'de ~%5).
- Çarpışma çubuk bir line-segment olarak engellerle kesişiyorsa game-over.
- Skor her aşılan engel +1; en iyi skor `localStorage` içinde tutulur.

## Dosyalar

- `index.html` — oyun mantığı, görsel, ses (WebAudio) — hepsi tek dosyada, build adımı yok.
