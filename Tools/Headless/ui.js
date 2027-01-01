// Arayüz dökümünü (html) gerçek USS dosyasıyla tarayıcıda çizer ve sahne render'ının üstüne koyar.
//   node Tools/Headless/ui.js klasör ad [ad...]     klasör/ad.html + klasör/ad.png -> klasör/ad_ui.png
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const root = path.resolve(__dirname, '../..'), res = path.join(root, 'Assets/Showdown/Resources');

function css() {
  let s = fs.readFileSync(path.join(res, 'UI/showdown.uss'), 'utf8');
  s = s.replace(/-unity-text-align:\s*(\w+)-(\w+)/g, (_, v, h) => `text-align:${h}` + (v === 'middle' ? ';justify-content:center' : ''))
    .replace(/-unity-text-outline-width:\s*(\d+)px/g, (_, n) => `-webkit-text-stroke-width:${2 * n}px;paint-order:stroke fill`).replace(/-unity-text-outline-color/g, '-webkit-text-stroke-color')
    .replace(/transition-[\w-]+:[^;]+;/g, '').replace(/:disabled/g, '.disabled').replace(/[^\n]*:(hover|active)[^\n]*\n/g, '');
  const fonts = fs.readdirSync(path.join(res, 'Fonts')).filter(f => f.endsWith('.ttf'))
    .map(f => `@font-face{font-family:'${f.slice(0, -4)}';src:url('file://${res}/Fonts/${f}')}`).join('');
  return `${fonts} html,body{margin:0} body{width:1920px;height:1080px;overflow:hidden;position:relative;background:#241509 center/cover;font-size:14px;color:#111}
    .ve,.shim-stretch{display:flex;flex-direction:column;flex-shrink:1;position:relative;box-sizing:border-box;border:0 solid transparent;min-width:0;min-height:0}
    .t-Label,.t-Button{font-size:inherit;color:inherit} .t-Button{background-color:#ccc} .unity-base-slider__dragger{position:absolute;top:50%}
    .t-ScrollView{overflow:hidden} .t-Slider{justify-content:center} .unity-scroll-view__content-container{flex-shrink:0}
    ${s} .shim-stretch{position:absolute;inset:0} .setting>.slider{align-self:center}`;
}

(async () => {
  const [folder, ...names] = process.argv.slice(2), dir = path.resolve(folder);
  const browser = await chromium.launch({ args: ['--allow-file-access-from-files'] });
  await Promise.all(names.map(async name => {
    const page = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
    const bg = fs.existsSync(path.join(dir, name + '.png')) ? `<style>body{background-image:url('file://${dir}/${name}.png')}</style>` : '';
    const file = path.join(dir, name + '_page.html');
    fs.writeFileSync(file, `<!doctype html><meta charset=utf-8><style>${css()}</style>${bg}` + fs.readFileSync(path.join(dir, name + '.html'), 'utf8'));
    await page.goto('file://' + file);
    await page.evaluate(() => document.fonts.ready);
    // Ekran dışına taşan ya da metni sığmayan öğeler.
    const bad = await page.evaluate(() => [...document.querySelectorAll('.ve')].filter(e => {
      const r = e.getBoundingClientRect();
      if (!r.width || !r.height || +getComputedStyle(e).opacity < 0.05 || e.closest('.t-ScrollView') || e.closest('.hand,.tag,.popup,.log.closed')) return false;
      return r.left < -2 || r.top < -2 || r.right > 1922 || r.bottom > 1082 || (e.childElementCount === 0 && e.textContent && e.scrollWidth > e.clientWidth + 3);
    }).map(e => e.className.replace(/ ?(ve|t-\w+)/g, '') + ' "' + e.textContent.slice(0, 40) + '"').slice(0, 8));
    await page.screenshot({ path: path.join(dir, name + '_ui.png') });
    console.log(name, bad.length ? 'TAŞMA: ' + bad.join(' | ') : 'tamam');
  }));
  await browser.close();
})();
