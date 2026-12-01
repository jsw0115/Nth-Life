// Figma 없이 플러그인을 돌려 보는 모의 검사예요: `node check.js` (`--sync`는 icons.json을 code.js에 넣어요).
// 화면 정의가 던지는 오류, 겹치는 자리, 원본과 다른 아이콘을 찾아요. 글자 크기·넘침은 실제 Figma에서만 알 수 있어요.
const fs = require('fs');
const path = require('path');
const assert = require('assert');

const codePath = path.join(__dirname, 'code.js');
const icons = JSON.parse(fs.readFileSync(path.join(__dirname, 'icons.json'), 'utf8'));
let code = fs.readFileSync(codePath, 'utf8');
// code.js 안의 생성 구간: 이름 → 원본에서 읽은 값
const read = (file) => JSON.parse(fs.readFileSync(path.join(__dirname, file), 'utf8'));
const thumbs = path.join(__dirname, '..', '..', 'art_source', 'figma_thumbs');
const sources = {
  ICONS: icons,
  SCENES: read('scenes.json'),
  THEME: read('theme.json'),
  CHARS: Object.fromEntries(fs.readdirSync(thumbs).filter((f) => f.endsWith('.png')).sort()
    .map((f) => [f.slice(0, -4), fs.readFileSync(path.join(thumbs, f)).toString('base64')])),
};
for (const [name, value] of Object.entries(sources)) {
  const block = new RegExp(`(// ${name}:BEGIN[^\\n]*\\nconst ${name} = )(.*)(;\\n// ${name}:END)`);
  assert.ok(block.test(code), `code.js에 ${name} 구간이 없어요`);
  if (process.argv.includes('--sync')) code = code.replace(block, (all, a, old, b) => a + JSON.stringify(value) + b);
  assert.deepStrictEqual(JSON.parse(code.match(block)[2]), value, `code.js의 ${name}이 원본과 달라요 (--sync)`);
}
if (process.argv.includes('--sync')) fs.writeFileSync(codePath, code);

// Unity 색(UiTheme.cs)이 theme.json과 같은지 봐요.
const uiTheme = fs.readFileSync(
  path.join(__dirname, '..', '..', 'Assets', '_Project', 'Scripts', 'UI', 'Kit', 'UiTheme.cs'), 'utf8');
for (const [name, hex] of Object.entries(sources.THEME.palette)) {
  assert.ok(uiTheme.includes('Hex(0x' + hex.slice(1) + ')'), `UiTheme.cs에 ${name} ${hex}가 없어요`);
}
for (const icon of icons.icons) {
  for (const shape of icon.shapes) {
    const n = shape.points.length;
    const ok = shape.kind === 'rect' ? n === 4 : shape.kind === 'circle' ? n === 3 : n >= 6 && n % 2 === 0;
    assert.ok(ok, `${icon.name}: ${shape.kind} 좌표 수가 잘못됐어요 (${n})`);
  }
}

let nextId = 0;
class Node {
  constructor(type, name = '') {
    Object.assign(this, { id: String(++nextId), type, name, children: [], parent: null, x: 0, y: 0 });
    Object.assign(this, { width: 100, height: 20, fills: [], strokes: [], effects: [], characters: '', data: {} });
    this.componentPropertyDefinitions = {};
  }
  appendChild(child) { this.insertChild(this.children.length, child); }
  insertChild(index, child) {
    child.remove();
    this.children.splice(index, 0, child);
    child.parent = this;
  }
  remove() {
    if (!this.parent) return;
    this.parent.children = this.parent.children.filter((c) => c !== this);
    this.parent = null;
  }
  resize(w, h) {
    assert.ok(w > 0 && h > 0, `${this.name}: 크기가 0 이하예요`);
    this.width = w; this.height = h;
  }
  rescale(k) { this.resize(this.width * k, this.height * k); }
  all() { return this.children.flatMap((c) => [c, ...c.all()]); }
  findOne(test) { return this.all().find(test) || null; }
  findAll(test) { return this.all().filter(test); }
  findAllWithCriteria({ types }) { return this.all().filter((n) => types.includes(n.type)); }
  clone() {
    const copy = new Node(this.type, this.name);
    Object.assign(copy, { width: this.width, height: this.height, characters: this.characters });
    this.children.forEach((c) => copy.appendChild(c.clone()));
    return copy;
  }
  setPluginData(k, v) { this.data[k] = v; }
  getPluginData(k) { return this.data[k] || ''; }
  setProperties() {}
  setRangeFontName() {}
  getStyledTextSegments() { return []; }
}

function component(type, name, parts = [], props = []) {
  const node = new Node(type, name);
  for (const p of props) node.componentPropertyDefinitions[p + '#0'] = {};
  node.createInstance = () => {
    const instance = new Node('INSTANCE', name);
    parts.forEach((part) => instance.appendChild(new Node('FRAME', part)));
    return instance;
  };
  return node;
}

async function run(page) {
  let message = null;
  const make = (type) => () => {
    const node = new Node(type);
    page.appendChild(node);
    return node;
  };
  const figma = {
    root: { children: [page] },
    currentPage: page,
    createText: make('TEXT'),
    createFrame: make('FRAME'),
    createRectangle: make('RECTANGLE'),
    createStar: make('STAR'),
    createEllipse: make('ELLIPSE'),
    createImage: (bytes) => ({ hash: 'image' + bytes.length }),
    base64Decode: (text) => Buffer.from(text, 'base64'),
    createNodeFromSvg: (svg) => {
      assert.ok(svg.startsWith('<svg') && !svg.includes('undefined'), 'SVG가 잘못됐어요');
      const node = make('FRAME')();
      node.resize(icons.width, icons.height);
      return node;
    },
    setCurrentPageAsync: async () => {},
    loadFontAsync: async () => {},
    viewport: { scrollAndZoomIntoView: () => {} },
    closePlugin: (text) => { message = text; },
  };
  new Function('figma', 'console', code)(figma, { error: (text) => console.log(text) });
  for (let i = 0; i < 100 && message === null; i++) await new Promise((r) => setImmediate(r));
  return message;
}

async function main() {
  const page = new Node('PAGE', '시안 v0.1');
  const button = component('COMPONENT_SET', 'Button', [], ['라벨']);
  for (const kind of ['주요', '보조', '비활성']) {
    button.appendChild(component('COMPONENT', '종류=' + kind, ['Label']));
  }
  [
    button,
    component('COMPONENT', 'Gauge', ['Track'], ['라벨', '값', '경고']),
    component('COMPONENT', 'Chip', [], ['글자']),
    component('COMPONENT', 'ChoiceCard', ['Icon', 'CatTag', 'CatText'],
      ['이름', '계열', '비용', '효과', '아이콘글자', '돈부족']),
    component('COMPONENT', 'ScenePlaceholder', ['Floor', 'Body']),
  ].forEach((c) => page.appendChild(c));

  const first = await run(page);
  console.log('첫 실행:', first);
  assert.ok(first && !first.includes('실패') && !first.startsWith('오류'), first);
  const frames = page.children.filter((n) => n.type === 'FRAME' && n.data.rev);
  const places = new Set(frames.map((f) => `${f.x},${f.y}`));
  assert.strictEqual(places.size, frames.length, '화면 자리가 겹쳐요');
  for (const name of ['SCR-02a 학년 · 초등', 'SCR-02e 마을 · 위험 멈춤', 'SCR-02h 집 안', 'SCR-02j 회사 미리 보기']) {
    const frame = frames.find((f) => f.name === name);
    assert.ok(frame && frame.findOne((n) => n.name.startsWith('icon/')), name + '에 그림 버튼이 없어요');
  }
  const second = await run(page);
  console.log('다시 실행:', second);
  assert.ok(second.startsWith('추가 0 · 교체 0'), '다시 실행하면 새로 만들면 안 돼요: ' + second);
  console.log(`통과: 화면 ${frames.length}개, 그림 ${icons.icons.length}개, 장면 ${sources.SCENES.scenes.length}개`);
}

main().catch((error) => {
  console.error('실패:', error.message);
  process.exit(1);
});
