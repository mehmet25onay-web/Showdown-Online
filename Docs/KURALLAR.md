# HTML sürümünden farklar

Kurallar HTML dosyasındaki koddan alındı. Oyundaki tam metin: ana menü > Kurallar.

## Eklenen

- **Tur sınırı:** 10, 20 ya da 30 tur sonunda altın + arsa toplamı en yüksek olan kazanır. "Son Kalan" seçilirse eskisi gibi tek kişi kalana kadar sürer.
- Duraklatma menüsünde "Oyunu şimdi bitir".
- Tur kendiliğinden biter, "Bitir" düğmesi yok.

## Düzeltilen hatalar

- Showdown'da biri çekilince (fold) son oyuncunun sırası atlanabiliyordu.
- Şans kartı; casus, döngü, polis ya da iflasla çakışınca kayboluyordu.
- Bot, son altınlarıyla kefalet ödeyip hemen iflas ediyordu.

## Aynen bırakılan, senin kararını bekleyen

| Durum | Şu an | Alışılmış poker kuralı |
|---|---|---|
| A-2-3-4-5 | Kent sayılmıyor | En düşük kent |
| Eller tam eşitse | Listede önce gelen oyuncu kazanıyor | Pot bölünür |
| Az altınla her şeyini koyan (all-in) | Potun tamamını kazanabiliyor | Yalnızca karşıladığı kadarını kazanır |
| 1 altını kalan, arsası olmayan oyuncu | Showdown masa payını ödeyince eleniyor | |
