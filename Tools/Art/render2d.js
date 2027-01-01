// Kare yüzlerini, oyun kartlarını ve arayüz simgelerini çizgi film tarzında SVG'den PNG'ye çizer.
// Kullanım: node Tools/Art/render2d.js [kareler] [kartlar] [simgeler]   (playwright gerekir; büstler: Tools/Art/portraits.py)
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
const ROOT = path.join(__dirname, '../../Assets/Showdown/Resources');
const data = (file, type) => `data:${type};base64,` + fs.readFileSync(file).toString('base64');
const font = f => data(path.join(ROOT, 'Fonts', f), 'font/ttf');
const INK = '#1a1013', PAPER = '#fffaf0';

// color: boya, deep: gölge tonu, light / ray: kare zemini ve ışınları
const SUIT = {
  heart:   { color: '#f04a48', deep: '#b42f4b', light: '#ffc9bd', ray: '#ffb3a8', shine: [7.2, 7.6, -30], shape: '<path d="M12 21.3S2.6 14.8 2.6 8.6C2.6 5.3 5.1 3.2 7.7 3.2c1.8 0 3.4 1 4.3 2.7.9-1.7 2.5-2.7 4.3-2.7 2.6 0 5.1 2.1 5.1 5.4 0 6.2-9.4 12.7-9.4 12.7Z"/>' },
  club:    { color: '#3ecb6c', deep: '#1f8c5c', light: '#c4f0bb', ray: '#a8e5a2', shine: [10.3, 5.2, -30], shape: '<circle cx="12" cy="7" r="4.7"/><circle cx="6.9" cy="14" r="4.7"/><circle cx="17.1" cy="14" r="4.7"/><path d="M9.8 8h4.4v6.4c.2 3 1 5.2 2.7 7.1h-9.8c1.7-1.9 2.5-4.1 2.7-7.1Z"/>' },
  spade:   { color: '#8592ff', deep: '#4f55c8', light: '#d3d7ff', ray: '#bac0ff', shine: [7.4, 12.2, -35], shape: '<path d="M12 2.3S3 9.2 3 14.3c0 2.8 2 4.5 4.3 4.5 1.6 0 3-.8 3.9-2.1-.2 2.2-1.1 3.8-2.7 5h7c-1.6-1.2-2.5-2.8-2.7-5 .9 1.3 2.3 2.1 3.9 2.1 2.3 0 4.3-1.7 4.3-4.5C21 9.2 12 2.3 12 2.3Z"/>' },
  diamond: { color: '#ff9d3e', deep: '#d36231', light: '#ffdcae', ray: '#ffcb8a', shine: [10, 8.4, -38], shape: '<path d="M12 1.8 19.8 12 12 22.2 4.2 12Z"/>' },
};
const PRICE = { heart: [2, 1, 3], club: [4, 2, 5], spade: [6, 3, 8], diamond: [10, 5, 14] };
const P = (suit, name) => ({ t: 'prop', suit, name }), D = n => ({ t: 'draw', n, name: 'KART +' + n });
const BOARD = [
  { t: 'start', name: 'BAŞLANGIÇ' }, P('heart', 'Sevgi Meydanı'), { t: 'suit', suit: 'heart', name: 'KUPA' }, P('heart', 'Yurts Arası'), D(1), P('heart', 'Pars Kalesi'), { t: 'spy', name: 'CASUS' }, P('heart', 'Kalpler Vadisi'),
  { t: 'jail', name: 'ZİYARET / CEZA' }, P('club', 'Doğa Hent'), { t: 'suit', suit: 'club', name: 'SİNEK' }, P('club', 'Yaşlı Tepe'), D(2), P('club', 'Yonca Yolu'), { t: 'swap', name: 'MAVİ DÖNGÜ' }, P('club', 'Garş Beton'),
  { t: 'police', name: 'POLİS' }, P('spade', 'İmran Kalesi'), { t: 'suit', suit: 'spade', name: 'MAÇA' }, P('spade', 'Gökkuşağı Zirvesi'), D(1), P('spade', 'İhtişamlı Köy'), D(1), D(1),
  { t: 'park', name: 'SERBEST PARK' }, P('diamond', 'Cennet Vadisi'), { t: 'suit', suit: 'diamond', name: 'KARO' }, P('diamond', 'Parıltılı Kule'), D(2), P('diamond', 'Kristal Saray'), D(1), D(2),
];

let serial = 0;
/** Kalın kontur, iki düz ton: şeklin sola yukarı kaymış kopyası aydınlık tondur. */
function paint(shape, color, deep, { w = 2.2, dx = -0.9, dy = -0.7 } = {}) {
  const id = 'c' + serial++;
  return `<g fill="${INK}" stroke="${INK}" stroke-width="${w}" stroke-linejoin="round">${shape}</g><clipPath id="${id}">${shape}</clipPath><g fill="${deep}">${shape}</g><g clip-path="url(#${id})"><g fill="${color}" transform="translate(${dx} ${dy})">${shape}</g></g>`;
}
const shine = (x, y, a, rx = 1.5, ry = 0.8) => `<ellipse cx="${x}" cy="${y}" rx="${rx}" ry="${ry}" transform="rotate(${a} ${x} ${y})" fill="#fff"/>`;
const suitMark = (s, w) => paint(SUIT[s].shape, SUIT[s].color, SUIT[s].deep, { w }) + shine(...SUIT[s].shine);
const star = (cx, cy, n, R, r, turn = 0) => Array.from({ length: n * 2 }, (_, i) => {
  const a = Math.PI * (i / n - 0.5) + turn * Math.PI / 180, k = i % 2 ? r : R;
  return (cx + k * Math.cos(a)).toFixed(2) + ',' + (cy + k * Math.sin(a)).toFixed(2);
}).join(' ');
const starMark = (cx, cy, R, w = 2) => paint(`<polygon points="${star(cx, cy, 5, R, R * 0.5)}"/>`, '#ffc63f', '#cf7f2e', { w, dx: -R * 0.08, dy: -R * 0.06 });
const miniCard = (x, y, a, suit) => `<g transform="rotate(${a} ${x} ${y})"><rect x="${x - 4.4}" y="${y - 6.2}" width="8.8" height="12.4" rx="1.3" fill="${PAPER}" stroke="${INK}" stroke-width="1.1"/><path d="M${x + 3.3} ${y - 5}v10h-7" fill="none" stroke="#d9cbd6" stroke-width=".7"/><g transform="translate(${x - 2.7} ${y - 2.8}) scale(.225)">${suitMark(suit, 3)}</g></g>`;
const stroke = (d, w = 1.4, color = INK) => `<path d="${d}" fill="none" stroke="${color}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"/>`;

const ICON = {
  start: starMark(12, 12.8, 11) + shine(9, 9, -35, 1.3, 0.7),
  jail: `<rect x="2.5" y="2.5" width="19" height="19" rx="2.2" fill="#3d3a66" stroke="${INK}" stroke-width="1.4"/>
    <g fill="#fff"><ellipse cx="9" cy="11.5" rx="2.3" ry="2.7"/><ellipse cx="15" cy="11.5" rx="2.3" ry="2.7"/></g><g fill="${INK}"><circle cx="9.7" cy="12.2" r="1"/><circle cx="14.3" cy="12.2" r="1"/></g>${stroke('M6.8 8.3l4 1.4M17.2 8.3l-4 1.4', 1.3)}
    ${[6.2, 12, 17.8].map(x => `<rect x="${x - 1.1}" y="3" width="2.2" height="18" fill="#cfd6e6" stroke="${INK}" stroke-width=".9"/>`).join('')}<rect x="2.5" y="2.5" width="19" height="19" rx="2.2" fill="none" stroke="${INK}" stroke-width="1.7"/>`,
  police: paint('<path d="M12 1.5c2.6 1.9 5.4 2.7 8.5 2.7.6 8.3-1.7 14.6-8.5 18.3C5.2 18.8 2.9 12.5 3.5 4.2c3.1 0 5.9-.8 8.5-2.7Z"/>', '#4f8df0', '#2a489f') + starMark(12, 12, 6, 1.5),
  park: paint('<path d="M10.4 13h3.2l.8 9H9.6Z"/>', '#a8663c', '#713f38', { w: 1.8, dx: -0.5 }) + paint('<circle cx="7.3" cy="11" r="4.6"/><circle cx="16.8" cy="10.8" r="4.7"/><circle cx="12" cy="6.8" r="5.4"/><circle cx="12" cy="12.4" r="4.4"/>', '#6ecb52', '#31865a', { w: 1.8 }) + stroke('M8.3 5.6c.5-1.3 1.7-2.1 3-2.2M4.8 10.8c.2-.9.7-1.5 1.5-1.9M15.6 13.8c1 .3 2 .1 2.8-.6', 0.7, '#2c7a53'),
  spy: paint('<path d="M12 4.5C6 4.5 2.3 9 1 12c1.3 3 5 7.5 11 7.5S21.7 15 23 12c-1.3-3-5-7.5-11-7.5Z"/>', PAPER, '#cfc5da', { w: 2, dy: -1.2, dx: 0 }) + `<circle cx="12" cy="12.2" r="5.2" fill="#ff9d3e" stroke="${INK}" stroke-width="1.1"/><circle cx="12" cy="12.2" r="2.5" fill="${INK}"/>${shine(10.3, 10.2, 0, 1, 1)}` + paint('<path d="M12 4.5C6 4.5 2.3 9 1 12c5-3.6 17-3.6 22 0-1.3-3-5-7.5-11-7.5Z"/>', '#85506f', '#55324f', { w: 1.2, dy: -0.8 }),
  swap: paint([0, 180].map(a => `<path transform="rotate(${a} 12 12)" d="M2.6 10.6A9.5 9.5 0 0 1 17.2 4.1L19 1.6 21.9 9.9 13.2 10 15 7.4A5.4 5.4 0 0 0 6.8 10.6Z"/>`).join(''), '#5cbcf4', '#3080c8', { w: 2, dx: -0.5, dy: -0.5 }),
  draw1: `<g transform="translate(12 12) scale(1.65) translate(-12 -12)">${miniCard(12, 12, 9, 'heart')}</g>`,
  draw2: `<g transform="translate(12 12) scale(1.45) translate(-12 -12)">${miniCard(8.6, 12.4, -15, 'club')}${miniCard(15.2, 11.8, 12, 'heart')}</g>`,
  coin: paint('<circle cx="12" cy="12" r="10"/>', '#ffc63f', '#cf7f2e', { w: 2.6, dx: -0.9, dy: -1.1 }) + `<circle cx="11.6" cy="11.6" r="7" fill="none" stroke="#a8602f" stroke-width="1.1"/><g fill="#8a4a2b" transform="translate(6.3 6) scale(.45)">${SUIT.spade.shape}</g>`,
  dice: paint('<rect x="2.5" y="2.5" width="19" height="19" rx="4.5"/>', PAPER, '#cfc5da', { w: 2.4, dx: -1.1, dy: -1.1 }) + `<g fill="${INK}">${[[7.3, 7.3], [16.3, 7.3], [11.8, 11.8], [7.3, 16.3], [16.3, 16.3]].map(([x, y]) => `<circle cx="${x}" cy="${y}" r="2"/>`).join('')}</g>`,
  cards: `<g transform="translate(12 12) scale(1.45) translate(-12 -12)">${miniCard(8.8, 12.3, -14, 'spade')}${miniCard(15, 11.9, 10, 'heart')}</g>`,
  menu: [5, 12, 19].map(y => `<path d="M4 ${y}h16" stroke="${INK}" stroke-width="5.6" stroke-linecap="round"/><path d="M4 ${y}h16" stroke="#ffc63f" stroke-width="3" stroke-linecap="round"/>`).join(''),
};
const svg = (inner, size, extra = '') => `<svg viewBox="0 0 24 24" width="${size}" height="${size}" style="overflow:visible;${extra}">${inner}</svg>`;
const CSS = `@font-face{font-family:G;font-weight:800;src:url(${font('Grandstander-ExtraBold.ttf')})}@font-face{font-family:G;font-weight:900;src:url(${font('Grandstander-Black.ttf')})}
*{box-sizing:border-box;margin:0;padding:0}body{background:transparent;font-family:G;font-weight:800;color:${INK}}
.lettering{font-weight:900;color:#fff;-webkit-text-stroke:15px ${INK};paint-order:stroke fill;white-space:nowrap;line-height:1}
.pill{display:flex;align-items:center;gap:12px;background:${PAPER};border:7px solid ${INK};border-radius:30px;line-height:1}
.hand{filter:url(#hand)}`;
// Elle çizilmiş gibi: çizgileri belli belirsiz titretir.
const HAND = (scale = 6) => `<svg width="0" height="0" style="position:absolute"><filter id="hand" x="-2%" y="-2%" width="104%" height="104%"><feTurbulence type="fractalNoise" baseFrequency=".011" numOctaves="2" seed="4"/><feDisplacementMap in="SourceGraphic" scale="${scale}" xChannelSelector="R" yChannelSelector="G"/></filter></svg>`;
const rays = (light, ray, x = 50, y = 50, n = 12) => `position:absolute;inset:0;background:repeating-conic-gradient(from 7deg at ${x}% ${y}%,${ray} 0 ${180 / n}deg,${light} ${180 / n}deg ${360 / n}deg)`;

// ---------------------------------------------------------------- Kareler
// [zemin, ışın, alt yazı]
const LOOK = {
  start: ['#ff7f5c', '#ff966f', 'yanından geçince +5 altın'], jail: ['#a9aecb', '#bcc1da', '1 tur bekle, sonra öde ya da 6 at'], police: ['#7fc4f2', '#9ad3f7', 'hapse git'], park: ['#a9dd6c', '#bde886', 'dinlen'],
  draw: ['#ffcf5a', '#ffdb80', 'desteden çek'], spy: ['#c79be0', '#d5b2ea', 'bir rakibin elini gör'], swap: ['#8ed8f5', '#aae4fa', 'bir kartını değiştir'],
};
function tile(c) {
  const corner = ['start', 'jail', 'police', 'park'].includes(c.t), W = 768, H = corner ? 768 : 512, s = SUIT[c.suit];
  const frame = `<div style="position:absolute;inset:0;border:13px solid ${INK}"></div>`;
  const line = 'position:absolute;left:0;right:0;display:flex;justify-content:center;align-items:center;';
  if (c.t === 'prop') {
    const [price, rent, full] = PRICE[c.suit];
    const pill = (label, v) => `<div class="pill" style="height:92px;padding:6px 20px 0">${`<span style="font-size:31px">${label}</span>`}<b style="font-weight:900;font-size:66px">${v}</b><span style="margin-top:-6px;height:50px">${svg(ICON.coin, 50)}</span></div>`;
    return [W, H, `<div style="${rays(s.light, s.ray, 50, 56)}"></div><div class="hand" style="position:absolute;inset:0">
      <div style="position:absolute;left:-20px;right:-20px;top:-20px;height:158px;background:${s.color};border-bottom:11px solid ${INK}"></div><div style="position:absolute;left:0;right:0;top:114px;height:13px;background:${s.deep}"></div>
      <div class="lettering" style="${line}top:30px;height:92px;font-size:${c.name.length > 15 ? 66 : 76}px">${c.name}</div>
      <div style="${line}top:158px">${svg(suitMark(c.suit, 2), 212)}</div>
      <div style="position:absolute;left:34px;right:34px;bottom:34px;display:flex;justify-content:space-between">${pill('FİYAT', price)}${pill('KİRA', `${rent}<span style="font-size:38px;color:#7d5c68">/${full}</span>`)}</div></div>` + frame];
  }
  const [light, ray, hint] = c.t === 'suit' ? [s.color, s.deep, 'elinde varsa +1, yoksa −1'] : LOOK[c.t];
  const mark = c.t === 'suit' ? `<g stroke="#fff" stroke-width="4.6" stroke-linejoin="round" fill="#fff">${s.shape}</g>` + suitMark(c.suit, 2) : ICON[c.t === 'draw' ? 'draw' + c.n : c.t];
  const size = corner ? 380 : 250;
  return [W, H, `<div style="${rays(light, ray, 50, 52)}"></div><div class="hand" style="position:absolute;inset:0">
    <div class="lettering" style="${line}top:${corner ? 44 : 32}px;height:${corner ? 110 : 84}px;font-size:${corner ? (c.name.length > 12 ? 84 : 100) : 78}px">${c.name}</div>
    <div style="${line}top:${corner ? 184 : 136}px">${svg(mark, size)}</div>
    <div style="${line}bottom:${corner ? 46 : 30}px"><div class="pill" style="height:${corner ? 84 : 72}px;padding:6px 30px 0;font-size:${corner ? (hint.length > 30 ? 35 : 42) : 36}px">${hint}</div></div></div>` + frame];
}

// ---------------------------------------------------------------- Oyun kartları (300 x 420 birim, iki kat çözünürlük)
const RANKS = ['2', '3', '4', '5', '6', '7', '8', '9', '10', 'J', 'Q', 'K', 'A'];
const PIPS = (() => { const L = 27, C = 50, R = 73, y = [20, 40, 60, 80]; const col = ys => ys.flatMap(v => [[L, v], [R, v]]);
  return { 2: [[C, 20], [C, 80]], 3: [[C, 20], [C, 50], [C, 80]], 4: col([20, 80]), 5: [...col([20, 80]), [C, 50]], 6: col([20, 50, 80]), 7: [...col([20, 50, 80]), [C, 35]], 8: [...col([20, 50, 80]), [C, 35], [C, 65]], 9: [...col(y), [C, 50]], 10: [...col(y), [C, 30], [C, 70]] }; })();
// J, Q, K: oyunun kendi karakterleri. Her takımda üç ayrı yüz; ikinci kullanımda ayna görüntüsü.
const COURT = {
  heart: { J: ['Tuggo'], Q: ['Hawaii'], K: ['Rocker'] }, club: { J: ['Pilot'], Q: ['Profesor'], K: ['Dede', 1] },
  spade: { J: ['Tuggo', 1], Q: ['Profesor', 1], K: ['Dede'] }, diamond: { J: ['Pilot', 1], Q: ['Hawaii', 1], K: ['Rocker', 1] },
};
// Başlığın büst üstündeki yeri: x, y (büst kenarına oran), ölçek, eğim
const HEAD = { Tuggo: [0.46, 0.27, 1, -6], Hawaii: [0.40, 0.385, 0.92, -8], Rocker: [0.50, 0.14, 1, 4], Pilot: [0.47, 0.21, 1.05, -4], Profesor: [0.46, 0.27, 0.95, -5], Dede: [0.42, 0.20, 1.05, -6] };
const HAT = {
  K: paint('<path d="M2 20 1 6.5l5.7 5L12 2.5l5.3 9L23 6.5 22 20Z"/>', '#ffc63f', '#cf7f2e', { w: 2 }) + `<path d="M2.3 17.3h19.4" stroke="${INK}" stroke-width=".9"/>` + [[1.2, 5.8], [12, 2], [22.8, 5.8]].map(([x, y]) => `<circle cx="${x}" cy="${y}" r="1.7" fill="#f04a48" stroke="${INK}" stroke-width=".9"/>`).join('') + [[7, 14.8], [12, 14.3], [17, 14.8]].map(([x, y]) => `<circle cx="${x}" cy="${y}" r="1" fill="#5cbcf4" stroke="${INK}" stroke-width=".6"/>`).join(''),
  Q: paint('<path d="M1.5 20C2 16 3 13.5 4.5 11.5c1.2 1.3 2 2 3.2 2.3C8.5 10 10 7 12 4.5c2 2.5 3.5 5.5 4.3 9.3 1.2-.3 2-1 3.2-2.3C21 13.5 22 16 22.5 20 15 17.8 9 17.8 1.5 20Z"/>', '#ffe08a', '#e39a3c', { w: 2 }) + `<g transform="translate(9.6 9.3) scale(.2)">${suitMark('heart', 4)}</g><circle cx="4.5" cy="11" r="1.2" fill="#ff7fa2" stroke="${INK}" stroke-width=".8"/><circle cx="19.5" cy="11" r="1.2" fill="#ff7fa2" stroke="${INK}" stroke-width=".8"/><circle cx="12" cy="4" r="1.5" fill="#ff7fa2" stroke="${INK}" stroke-width=".8"/>`,
  J: paint('<path d="M16.5 13C16 7 18.5 2.5 23.5 1c.3 5-1.5 9.5-5 12.5Z"/>', '#ff7f5c', '#c9434b', { w: 1.6, dx: -0.6 }) + stroke('M17.8 12.5C18.3 8.5 19.8 5.5 22 3.5', 0.6) + paint('<path d="M2.5 19c-.8-6 3-10.5 9.7-10.5S21.8 13 21 19c-6-1.8-12.5-1.8-18.5 0Z"/>', '#6aa8ff', '#3b5fc0', { w: 2 }) + paint('<path d="M1 20.5c7-2.6 15-2.6 22 0l-.6-3.3c-6.8-2.3-14-2.3-20.8 0Z"/>', '#ffc63f', '#cf7f2e', { w: 1.4, dy: -0.5 }),
};
const bust = name => data(path.join(__dirname, 'busts', name + '.png'), 'image/png');

function card(rank, suit) {
  const s = SUIT[suit], wide = rank === '10';
  const corner = `<div style="position:absolute;left:12px;top:15px;width:56px;text-align:center"><div style="font-weight:900;font-size:${wide ? 50 : 60}px;letter-spacing:${wide ? -5 : 0}px;line-height:.9;color:${s.color};-webkit-text-stroke:7px ${INK};paint-order:stroke fill;margin-left:${wide ? -4 : 0}px">${rank}</div>${svg(suitMark(suit, 3), 36, 'margin-top:1px')}</div>`;
  let mid;
  if (PIPS[rank]) mid = PIPS[rank].map(([x, y]) => `<div style="position:absolute;left:${60 + (x - 50) * 1.62 + 90 - 29}px;top:${y / 100 * 420 - 29}px;${y > 50 ? 'transform:rotate(180deg)' : ''}">${svg(suitMark(suit, 2.6), 58)}</div>`).join('');
  else if (rank === 'A') mid = `<div style="position:absolute;left:66px;right:66px;top:88px;bottom:88px;border-radius:50%;background:repeating-conic-gradient(from 5deg,${s.ray} 0 15deg,transparent 15deg 30deg)"></div><div style="position:absolute;inset:0;display:flex;align-items:center;justify-content:center">${svg(suitMark(suit, 1.8), 176)}</div>`;
  else {
    const [who, flip] = COURT[suit][rank], [hx, hy, k, a] = HEAD[who], B = 262, left = 150 - B * (flip ? 1 - hx : hx) + (flip ? -8 : 8), top = 160, hat = 128 * k;
    mid = `<div style="position:absolute;left:60px;right:60px;top:42px;bottom:42px;border:6px solid ${INK};border-radius:20px;overflow:hidden"><div style="${rays(s.light, s.ray, 50, 40)}"></div>
      <div style="position:absolute;left:${-66 + left}px;top:${-48 + top}px;width:${B}px;height:${B}px;${flip ? 'transform:scaleX(-1)' : ''}"><img src="${bust(who)}" style="width:100%;height:100%"><div style="position:absolute;left:${hx * B - hat / 2}px;top:${hy * B - hat * 0.8}px;transform:rotate(${a}deg)">${svg(HAT[rank], hat)}</div></div></div>`;
  }
  return [300, 420, `<div style="position:absolute;inset:0;border-radius:26px;background:${PAPER};overflow:hidden"><div class="hand" style="position:absolute;inset:0">${mid}${corner}<div style="position:absolute;inset:0;transform:rotate(180deg)">${corner}</div></div><div style="position:absolute;inset:0;border:7px solid ${INK};border-radius:26px"></div></div>`];
}
// Sırt: maça suratlı, dişlerini sıkan maskot
const FACE = `<g>${paint(SUIT.spade.shape, '#ffc63f', '#cf7f2e', { w: 1.7 })}<g fill="#fff" stroke="${INK}" stroke-width=".55"><ellipse cx="9" cy="12.6" rx="2" ry="2.3"/><ellipse cx="15" cy="12.6" rx="2" ry="2.3"/></g><circle cx="9.7" cy="13" r=".85" fill="${INK}"/><circle cx="14.3" cy="13" r=".85" fill="${INK}"/>${stroke('M6.6 9.6l4.3 1.7M17.4 9.6l-4.3 1.7', 1.1)}<path d="M8.3 15.9h7.4v1.9H8.3Z" fill="#fff" stroke="${INK}" stroke-width=".55" stroke-linejoin="round"/><path d="M10.1 15.9v1.9M12 15.9v1.9M13.9 15.9v1.9" stroke="${INK}" stroke-width=".4"/></g>`;
const back = (() => {
  const marks = []; for (let j = 0; j < 9; j++) for (let i = 0; i < 6; i++) marks.push(`<div style="position:absolute;left:${i * 54 + (j % 2) * 27 - 22}px;top:${j * 50 - 14}px;opacity:.9">${`<svg viewBox="0 0 24 24" width="28" height="28"><g fill="#8f2f4a">${SUIT[['spade', 'heart', 'club', 'diamond'][(i + j) % 4]].shape}</g></svg>`}</div>`);
  return [300, 420, `<div style="position:absolute;inset:0;border-radius:26px;background:${PAPER};overflow:hidden"><div class="hand" style="position:absolute;inset:0"><div style="position:absolute;inset:20px;border-radius:16px;border:6px solid ${INK};background:#c9434f;overflow:hidden">${marks.join('')}</div>
    <div style="position:absolute;left:55px;top:115px;width:190px;height:190px;border-radius:50%;border:7px solid ${INK};overflow:hidden"><div style="${rays('#ff9f6b', '#ffb184')}"></div></div><div style="position:absolute;left:69px;top:125px">${svg(FACE, 162)}</div></div><div style="position:absolute;inset:0;border:7px solid ${INK};border-radius:26px"></div></div>`];
})();

const logo = [1024, 1024, `<div class="hand" style="position:absolute;inset:0"><svg viewBox="0 0 1024 1024" width="1024" height="1024"><defs><path id="t" d="M512 512m-362 0a362 362 0 1 1 724 0a362 362 0 1 1 -724 0"/></defs><g fill="none"><circle cx="512" cy="512" r="488" stroke="${INK}" stroke-width="30"/><circle cx="512" cy="512" r="488" stroke="#ffc63f" stroke-width="14"/><circle cx="512" cy="512" r="318" stroke="${INK}" stroke-width="26"/><circle cx="512" cy="512" r="318" stroke="#ffc63f" stroke-width="11"/></g>
  <g font-family="G" font-weight="900" font-size="140" fill="#ffd257" stroke="${INK}" stroke-width="24" stroke-linejoin="round" paint-order="stroke" letter-spacing="26"><text><textPath href="#t" startOffset="3.5%">SHOWDOWN</textPath></text><text><textPath href="#t" startOffset="53.5%">SHOWDOWN</textPath></text></g>
  ${['heart', 'club', 'spade', 'diamond'].map((s, i) => `<g transform="rotate(${i * 90} 512 512) translate(440 238) scale(6)">${suitMark(s, 2)}</g>`).join('')}</svg></div>`];

(async () => {
  const only = process.argv.slice(2), want = k => !only.length || only.includes(k), jobs = [];
  if (want('kareler')) BOARD.forEach((c, i) => jobs.push([`Tiles/${String(i).padStart(2, '0')}.png`, tile(c), 1.5, 5]));
  if (want('kartlar')) { for (const s of Object.keys(SUIT)) for (const r of RANKS) jobs.push([`Cards/${s}_${r}.png`, card(r, s), 2, 3]); jobs.push(['Cards/back.png', back, 2, 3]); }
  if (want('simgeler')) {
    jobs.push(['UI/board_logo.png', logo, 1, 7]);
    for (const k of ['coin', 'cards', 'start', 'jail', 'dice', 'menu']) jobs.push([`UI/icon_${k}.png`, [128, 128, svg(ICON[k], 112, 'margin:8px')], 1, 0]);
    for (const s of Object.keys(SUIT)) jobs.push([`UI/suit_${s}.png`, [128, 128, svg(suitMark(s, 2.8), 112, 'margin:8px')], 1, 0]);
  }
  const browser = await chromium.launch();
  await Promise.all([0, 1, 2, 3].map(async k => {
    const pages = {};
    for (let i = k; i < jobs.length; i += 4) {
      const [file, [w, h, html], scale, wobble] = jobs[i], page = pages[scale] = pages[scale] || await (await browser.newContext({ deviceScaleFactor: scale })).newPage();
      await page.setViewportSize({ width: w, height: h });
      await page.setContent(`<style>${CSS}</style>${HAND(wobble)}<div style="position:relative;width:${w}px;height:${h}px;overflow:hidden">${html}</div>`);
      await page.evaluate(() => Promise.all([document.fonts.ready, ...[...document.images].map(i => i.decode())]));
      await page.screenshot({ path: path.join(ROOT, file), omitBackground: true });
    }
  }));
  await browser.close();
  console.log(jobs.length, 'çizim');
})();
