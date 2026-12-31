// Kare yüzlerini, oyun kartlarını ve arayüz simgelerini SVG'den PNG'ye çizer.
// Kullanım: node Tools/Art/render2d.js   (playwright gerekir)
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
const ROOT = path.join(__dirname, '../../Assets/Showdown/Resources');
const font = f => 'data:font/ttf;base64,' + fs.readFileSync(path.join(ROOT, 'Fonts', f)).toString('base64');

const SUIT = {
  heart:   { color: '#E53E3E', deep: '#5a1212', shape: '<path d="M12 21.3S2.6 14.8 2.6 8.6C2.6 5.3 5.1 3.2 7.7 3.2c1.8 0 3.4 1 4.3 2.7.9-1.7 2.5-2.7 4.3-2.7 2.6 0 5.1 2.1 5.1 5.4 0 6.2-9.4 12.7-9.4 12.7Z"/>' },
  club:    { color: '#22C55E', deep: '#0e4423', shape: '<circle cx="12" cy="7" r="4.7"/><circle cx="6.9" cy="14" r="4.7"/><circle cx="17.1" cy="14" r="4.7"/><path d="M10.2 9h3.6v5.4c.2 3 1 5.2 2.7 7.1h-9c1.700-1.9 2.500-4.100 2.700-7.100Z"/>' },
  spade:   { color: '#818CF8', deep: '#23265e', shape: '<path d="M12 2.300S3 9.200 3 14.300c0 2.800 2 4.500 4.300 4.500 1.600 0 3-.8 3.900-2.100-.2 2.200-1.100 3.800-2.700 5h7c-1.600-1.200-2.500-2.800-2.700-5 .9 1.300 2.300 2.100 3.900 2.100 2.300 0 4.300-1.700 4.300-4.500C21 9.200 12 2.300 12 2.300Z"/>' },
  diamond: { color: '#FB923C', deep: '#6a3208', shape: '<path d="M12 1.800 19.800 12 12 22.200 4.200 12Z"/>' },
};
const PRICE = { heart: [2, 1, 3], club: [4, 2, 5], spade: [6, 3, 8], diamond: [10, 5, 14] };
const P = (suit, name) => ({ t: 'prop', suit, name }), D = n => ({ t: 'draw', n, name: 'KART +' + n });
const BOARD = [
  { t: 'start', name: 'BAŞLANGIÇ' }, P('heart', 'Sevgi Meydanı'), { t: 'suit', suit: 'heart', name: 'KUPA' }, P('heart', 'Yurts Arası'), D(1), P('heart', 'Pars Kalesi'), { t: 'spy', name: 'CASUS' }, P('heart', 'Kalpler Vadisi'),
  { t: 'jail', name: 'ZİYARET / CEZA' }, P('club', 'Doğa Hent'), { t: 'suit', suit: 'club', name: 'SİNEK' }, P('club', 'Yaşlı Tepe'), D(2), P('club', 'Yonca Yolu'), { t: 'swap', name: 'MAVİ DÖNGÜ' }, P('club', 'Garş Beton'),
  { t: 'police', name: 'POLİS' }, P('spade', 'İmran Kalesi'), { t: 'suit', suit: 'spade', name: 'MAÇA' }, P('spade', 'Gökkuşağı Zirvesi'), D(1), P('spade', 'İhtişamlı Köy'), D(1), D(1),
  { t: 'park', name: 'SERBEST PARK' }, P('diamond', 'Cennet Vadisi'), { t: 'suit', suit: 'diamond', name: 'KARO' }, P('diamond', 'Parıltılı Kule'), D(2), P('diamond', 'Kristal Saray'), D(1), D(2),
];
const LOOK = {
  start: ['#C9A84C', '#4a3510', 'yanından geçince +5 altın'], jail: ['#8fa3b5', '#1f2a35', '1 tur bekle, sonra öde ya da 6 at'], police: ['#7fb2ff', '#14264a', 'hapse git'],
  park: ['#7bd88f', '#17402a', 'dinlen'], draw: ['#E8C890', '#4b2f14', 'desteden çek'], spy: ['#e0a458', '#3d1d10', 'bir rakibin elini gör'], swap: ['#63b3ed', '#0f2f4f', 'bir kartını değiştir'], suit: [null, null, 'elinde varsa +1, yoksa −1'],
};
const star = (cx, cy, n, R, r, rot = -90) => Array.from({ length: n * 2 }, (_, i) => { const a = (rot + i * 180 / n) * Math.PI / 180, q = i % 2 ? r : R; return (cx + q * Math.cos(a)).toFixed(2) + ',' + (cy + q * Math.sin(a)).toFixed(2); }).join(' ');
const cardShape = (x, y, rot, s = 'spade') => `<g transform="translate(${x} ${y}) rotate(${rot})"><rect x="-4" y="-5.600" width="8" height="11.200" rx="1" fill="#F5EDD8" stroke="#1A0F08" stroke-width=".35"/><g transform="translate(-2.200 -2.200) scale(.185)" fill="${s === 'heart' || s === 'diamond' ? '#C0392B' : '#1A0F08'}">${SUIT[s].shape}</g></g>`;
const ICON = {
  start: '<g fill="currentColor"><polygon points="' + star(12, 12, 4, 10.500, 2.600) + '"/><polygon opacity=".55" points="' + star(12, 12, 4, 6.800, 2.200, -45) + '"/></g><circle cx="12" cy="12" r="10.800" fill="none" stroke="currentColor" stroke-width=".7"/>',
  jail: '<g fill="none" stroke="currentColor" stroke-width="1.500"><rect x="3" y="3" width="18" height="18" rx="1.500"/><path d="M7.500 3v18M12 3v18M16.500 3v18M3 9h18M3 15.500h18"/></g>',
  police: '<path fill="currentColor" d="M12 1.500 20.500 4.500v7c0 5.300-3.600 9.200-8.500 11-4.900-1.800-8.500-5.700-8.500-11v-7Z"/><polygon fill="#14264a" points="' + star(12, 11.500, 5, 5.800, 2.500) + '"/>',
  park: '<g fill="currentColor"><circle cx="8" cy="9" r="5"/><circle cx="15.500" cy="8" r="5.500"/><circle cx="12" cy="13" r="5"/><path d="M11 13h2v9h-2z"/><path d="M3 21.300h18v1H3z"/></g>',
  spy: '<path fill="currentColor" d="M12 5C6 5 2.300 9.500 1 12c1.300 2.500 5 7 11 7s9.700-4.500 11-7c-1.300-2.500-5-7-11-7Z"/><circle cx="12" cy="12" r="5" fill="#3d1d10"/><circle cx="12" cy="12" r="2.700" fill="currentColor"/>',
  swap: '<g fill="currentColor"><path d="M4 11a8 8 0 0 1 13.500-5.200L15.300 8H22V1.300l-2.400 2.400A11 11 0 0 0 1 11Z"/><path d="M20 13a8 8 0 0 1-13.500 5.200L8.700 16H2v6.700l2.400-2.400A11 11 0 0 0 23 13Z"/></g>',
  draw1: '<g transform="translate(12 12) scale(1.8) translate(-12 -12)">' + cardShape(12, 12, 8, 'heart') + '</g>', draw2: '<g transform="translate(12 12) scale(1.6) translate(-12 -12)">' + cardShape(8.800, 12.300, -14, 'club') + cardShape(15, 11.800, 12, 'heart') + '</g>',
  coin: '<circle cx="12" cy="12" r="10.500" fill="#B8862F"/><circle cx="12" cy="12" r="9.300" fill="#E9C764"/><circle cx="12" cy="12" r="7" fill="none" stroke="#9A6E1F" stroke-width=".9"/><g fill="#9A6E1F" transform="translate(6.600 6.300) scale(.45)">' + SUIT.spade.shape + '</g>',
  dice: '<rect x="2.500" y="2.500" width="19" height="19" rx="4" fill="currentColor"/><g fill="#1A0F08"><circle cx="7.500" cy="7.500" r="1.800"/><circle cx="16.500" cy="7.500" r="1.800"/><circle cx="12" cy="12" r="1.800"/><circle cx="7.500" cy="16.500" r="1.800"/><circle cx="16.500" cy="16.500" r="1.800"/></g>',
  cards: '<g fill="currentColor"><rect x="3" y="5" width="10" height="14.500" rx="1.600" transform="rotate(-10 8 12)" opacity=".6"/><rect x="10" y="4.500" width="10" height="14.500" rx="1.600" transform="rotate(8 15 12)"/></g>',
  home: '<path fill="currentColor" d="M12 2.500 1.800 11.500h3V21h5.200v-6h4v6h5.200v-9.500h3Z"/>',
  lock: '<path fill="currentColor" d="M6.500 10V7.500a5.500 5.500 0 0 1 11 0V10H19v11.500H5V10Zm2.500 0h6V7.500a3 3 0 0 0-6 0Z"/>',
  crown: '<path fill="currentColor" d="M2 7l5 4.500L12 3.500l5 8L22 7l-2 11.500H4ZM4 20h16v2H4z"/>',
  skull: '<path fill="currentColor" fill-rule="evenodd" d="M12 2C6.500 2 3 6 3 10.800c0 3 1.500 5.200 3.500 6.500V21h2.700v-2h1.500v2h2.600v-2h1.500v2h2.700v-3.700c2-1.300 3.500-3.500 3.500-6.500C21 6 17.500 2 12 2ZM8.300 9.300a2.200 2.200 0 1 1 0 4.400 2.200 2.200 0 0 1 0-4.400Zm7.400 0a2.200 2.200 0 1 1 0 4.400 2.200 2.200 0 0 1 0-4.400ZM12 13.800l1.200 2.200h-2.400Z"/>',
  menu: '<path fill="currentColor" d="M3 5h18v2.600H3zM3 10.700h18v2.600H3zM3 16.400h18V19H3z"/>',
  clover: '<g fill="currentColor"><circle cx="8" cy="8" r="4.300"/><circle cx="16" cy="8" r="4.300"/><circle cx="8" cy="15" r="4.300"/><circle cx="16" cy="15" r="4.300"/><path d="M11 12h2l3 10h-2Z"/></g>',
};
const svg = (inner, size, extra = '') => `<svg viewBox="0 0 24 24" width="${size}" height="${size}" style="${extra}">${inner}</svg>`;
const CSS = `@font-face{font-family:Oswald;font-weight:500;src:url(${font('Oswald-Medium.ttf')})}@font-face{font-family:Oswald;font-weight:700;src:url(${font('Oswald-Bold.ttf')})}@font-face{font-family:Playfair;font-weight:900;src:url(${font('Playfair-Black.ttf')})}
*{box-sizing:border-box;margin:0;padding:0}body{background:transparent;font-family:Oswald}`;

function tile(c) {
  const suit = c.suit && SUIT[c.suit], look = LOOK[c.t] || [];
  const color = suit ? suit.color : look[0], deep = suit ? suit.deep : look[1], corner = ['start', 'jail', 'police', 'park'].includes(c.t);
  const W = 768, H = corner ? 768 : 512, big = corner ? 330 : 210;
  const icon = suit ? `<g fill="${color}">${suit.shape}</g>` : ICON[c.t === 'draw' ? 'draw' + c.n : c.t];
  const frame = `<div style="position:absolute;inset:0;background:linear-gradient(145deg,#f3d98f,#8d6a25 35%,#e2c063 60%,#6d4f18)"></div><div style="position:absolute;inset:16px;background:#1A0F08"></div>
    <div style="position:absolute;inset:22px;background:radial-gradient(ellipse at 50% 45%,${deep},#1A0F08 95%)"></div><div style="position:absolute;inset:34px;border:2px solid rgba(233,199,100,.55)"></div>`;
  let body;
  if (c.t === 'prop') {
    const [price, rent, full] = PRICE[c.suit];
    const chip = (label, v) => `<div style="display:flex;align-items:center;gap:12px;font-size:34px;color:#EAD9B8;letter-spacing:1px">${label}<b style="font-size:62px;color:#F0D080;line-height:1">${v}</b>${svg(ICON.coin, 50)}</div>`;
    body = `<div style="position:absolute;inset:22px 22px auto;height:120px;background:linear-gradient(90deg,${deep},${color} 50%,${deep})"></div>
      <div style="position:absolute;left:0;right:0;top:22px;height:120px;display:flex;align-items:center;justify-content:center;font:900 66px Playfair;color:#fff8e6;text-shadow:0 4px 0 rgba(0,0,0,.45)">${c.name}</div>
      <div style="position:absolute;left:0;right:0;top:160px;text-align:center;opacity:.9">${svg(icon, 190, 'filter:drop-shadow(0 6px 10px rgba(0,0,0,.6))')}</div>
      <div style="position:absolute;left:64px;right:64px;bottom:50px;display:flex;justify-content:space-between">${chip('FİYAT', price)}${chip('KİRA', rent + '<span style="font-size:34px;color:#cbb37a"> / ' + full + '</span>')}</div>`;
  } else {
    body = `<div style="position:absolute;inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;color:${color}">
      <div style="font:900 ${corner ? 74 : 62}px Playfair;color:#fff8e6;text-shadow:0 4px 0 rgba(0,0,0,.45);margin-bottom:${corner ? 26 : 8}px">${c.name}</div>
      ${svg(icon, big, 'filter:drop-shadow(0 8px 12px rgba(0,0,0,.6))')}
      <div style="font-size:${corner ? 36 : 32}px;color:#EAD9B8;letter-spacing:1px;margin-top:${corner ? 26 : 10}px">${look[2]}</div></div>`;
  }
  return [W, H, frame + body];
}

const RANKS = ['2', '3', '4', '5', '6', '7', '8', '9', '10', 'J', 'Q', 'K', 'A'];
const PIPS = (() => { const L = 27, C = 50, R = 73, y = [20, 40, 60, 80]; const col = ys => ys.flatMap(v => [[L, v], [R, v]]);
  return { 2: [[C, 20], [C, 80]], 3: [[C, 20], [C, 50], [C, 80]], 4: col([20, 80]), 5: [...col([20, 80]), [C, 50]], 6: col([20, 50, 80]), 7: [...col([20, 50, 80]), [C, 35]], 8: [...col([20, 50, 80]), [C, 35], [C, 65]], 9: [...col(y), [C, 50]], 10: [...col(y), [C, 30], [C, 70]] }; })();
function card(rank, suit) {
  const s = SUIT[suit], ink = suit === 'heart' || suit === 'diamond' ? '#B8271F' : '#17120E', shape = `<g fill="${ink}">${s.shape}</g>`;
  const corner = `<div style="position:absolute;left:14px;top:8px;width:44px;text-align:center;color:${ink};line-height:1"><div style="font:700 ${rank === '10' ? 42 : 48}px Oswald;letter-spacing:${rank === '10' ? -3 : 0}px;line-height:1.050">${rank}</div>${svg(shape, 34)}</div>`;
  let mid;
  if (PIPS[rank]) mid = PIPS[rank].map(([x, y]) => `<div style="position:absolute;left:${60 + (x - 50) * 1.700 + 90 - 28}px;top:${y / 100 * 420 - 28}px;${y > 50 ? 'transform:rotate(180deg)' : ''}">${svg(shape, 56)}</div>`).join('');
  else if (rank === 'A') mid = `<div style="position:absolute;inset:0;display:flex;align-items:center;justify-content:center">${svg(shape, 170)}</div>`;
  else mid = `<div style="position:absolute;left:62px;right:62px;top:56px;bottom:56px;border:3px solid ${ink};outline:1.500px solid #B8862F;outline-offset:4px;background:repeating-linear-gradient(45deg,rgba(184,134,47,.16) 0 7px,transparent 7px 14px);display:flex;flex-direction:column;align-items:center;justify-content:center;color:#B8862F">${svg(ICON.crown, 74)}<div style="font:900 132px Playfair;line-height:.95;color:${ink}">${rank}</div>${svg(shape, 58)}</div>`;
  return [300, 420, `<div style="position:absolute;inset:0;border-radius:22px;background:linear-gradient(160deg,#fffdf6,#efe4c9);border:2px solid #c9b78f;overflow:hidden">${mid}${corner}<div style="position:absolute;inset:0;transform:rotate(180deg)">${corner}</div></div>`];
}
const back = [300, 420, `<div style="position:absolute;inset:0;border-radius:22px;background:#efe4c9;overflow:hidden"><div style="position:absolute;inset:14px;border-radius:12px;background:repeating-linear-gradient(45deg,#6d1616 0 10px,#8B1A1A 10px 20px);border:4px solid #C9A84C"></div><div style="position:absolute;inset:0;display:flex;align-items:center;justify-content:center"><div style="width:150px;height:150px;border-radius:50%;background:#2C1A0E;border:5px solid #C9A84C;display:flex;align-items:center;justify-content:center;color:#F0D080">${svg(ICON.start, 116)}</div></div></div>`];
const logo = [1024, 1024, `<div style="position:absolute;inset:0;display:flex;align-items:center;justify-content:center"><svg viewBox="0 0 1024 1024" width="1024" height="1024"><defs><path id="t" d="M512 512m-372 0a372 372 0 1 1 744 0a372 372 0 1 1 -744 0"/></defs><g fill="none" stroke="#E9C764"><circle cx="512" cy="512" r="500" stroke-width="10"/><circle cx="512" cy="512" r="480" stroke-width="3"/><circle cx="512" cy="512" r="338" stroke-width="6"/></g><text font-family="Playfair" font-weight="900" font-size="112" fill="#E9C764" letter-spacing="34"><textPath href="#t" startOffset="3%">SHOWDOWN</textPath></text><text font-family="Playfair" font-weight="900" font-size="112" fill="#E9C764" letter-spacing="34"><textPath href="#t" startOffset="53%">SHOWDOWN</textPath></text>${['heart', 'club', 'spade', 'diamond'].map((s, i) => `<g transform="rotate(${i * 90} 512 512) translate(452 210) scale(5)" fill="${SUIT[s].color}">${SUIT[s].shape}</g>`).join('')}</svg></div>`];

(async () => {
  const browser = await chromium.launch(), page = await browser.newPage();
  const shot = async (file, [w, h, html]) => {
    await page.setViewportSize({ width: w, height: h });
    await page.setContent(`<style>${CSS}</style><div style="position:relative;width:${w}px;height:${h}px">${html}</div>`);
    await page.evaluate(() => document.fonts.ready);
    const out = path.join(ROOT, file); fs.mkdirSync(path.dirname(out), { recursive: true });
    await page.screenshot({ path: out, omitBackground: true });
  };
  for (let i = 0; i < BOARD.length; i++) await shot(`Tiles/${String(i).padStart(2, '0')}.png`, tile(BOARD[i]));
  for (const s of Object.keys(SUIT)) for (const r of RANKS) await shot(`Cards/${s}_${r}.png`, card(r, s));
  await shot('Cards/back.png', back);
  await shot('UI/board_logo.png', logo);
  for (const k of Object.keys(ICON)) await shot(`UI/icon_${k}.png`, [128, 128, `<div style="color:#F5EDD8">${svg(ICON[k], 128)}</div>`]);
  for (const s of Object.keys(SUIT)) await shot(`UI/suit_${s}.png`, [128, 128, svg(`<g fill="${SUIT[s].color}">${SUIT[s].shape}</g>`, 128)]);
  await browser.close();
})();
