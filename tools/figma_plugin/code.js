// Unity가 내보낸 manifest.json을 읽어 한 페이지에 화면 프레임을 모두 만들어요.
// 좌표·크기는 시안 단위(360×640)이고 Figma 단위(px)와 1:1로 써요.
figma.showUI(__html__, { width: 340, height: 260 });

const FONT_FALLBACK = { family: 'Inter', style: 'Regular' };

function rgba(hex) {
  const n = (i) => parseInt(hex.substr(i, 2), 16) / 255;
  return { color: { r: n(0), g: n(2), b: n(4) }, a: hex.length >= 8 ? n(6) : 1 };
}

function solid(hex, opacity) {
  const c = rgba(hex);
  return { type: 'SOLID', color: c.color, opacity: c.a * (opacity === undefined ? 1 : opacity) };
}

// 글꼴 에셋 이름("NotoSansKR SDF", "Jua SDF")을 Figma 글꼴로 바꿔요.
function fontFor(node) {
  const family = node.font.indexOf('Jua') >= 0 ? 'Jua' : 'Noto Sans KR';
  const style = node.bold && family !== 'Jua' ? 'Bold' : 'Regular';
  return { family, style };
}

async function loadFont(font) {
  try { await figma.loadFontAsync(font); return font; }
  catch (e) { await figma.loadFontAsync(FONT_FALLBACK); return FONT_FALLBACK; }
}

function shadow(node) {
  if (!node.shadowColor) return [];
  const c = rgba(node.shadowColor);
  return [{ type: 'DROP_SHADOW', color: { r: c.color.r, g: c.color.g, b: c.color.b, a: c.a },
    offset: { x: node.shadowX, y: node.shadowY }, radius: 0, visible: true, blendMode: 'NORMAL' }];
}

function place(figNode, node, frame) {
  figNode.name = node.name;
  frame.appendChild(figNode);
  figNode.x = node.x;
  figNode.y = node.y;
  figNode.resize(Math.max(node.w, 0.01), Math.max(node.h, 0.01));
}

function addRect(node, frame) {
  const rect = figma.createRectangle();
  place(rect, node, frame);
  rect.fills = [solid(node.color)];
  rect.cornerRadius = node.radius;
  rect.effects = shadow(node);
}

function addImage(node, frame, images) {
  const rect = figma.createRectangle();
  place(rect, node, frame);
  const data = images[node.image];
  if (data) {
    const image = figma.createImage(figma.base64Decode(data));
    rect.fills = [{ type: 'IMAGE', imageHash: image.hash, scaleMode: 'FIT', opacity: node.opacity }];
  }
}

async function addText(node, frame) {
  const font = await loadFont(fontFor(node));
  const text = figma.createText();
  frame.appendChild(text);
  text.fontName = font;
  text.characters = node.text;
  text.fontSize = Math.max(node.fontSize, 1);
  text.fills = [solid(node.color, node.opacity)];
  text.textAutoResize = 'NONE';
  text.textAlignHorizontal = node.alignH === 'Center' ? 'CENTER' : node.alignH === 'Right' ? 'RIGHT' : 'LEFT';
  text.textAlignVertical = node.alignV === 'Top' ? 'TOP' : node.alignV === 'Bottom' ? 'BOTTOM' : 'CENTER';
  text.name = node.name;
  text.x = node.x;
  text.y = node.y;
  text.resize(Math.max(node.w, 1), Math.max(node.h, 1));
}

async function buildScreen(screen, images, withRef) {
  const frame = figma.createFrame();
  frame.name = screen.id + ' ' + screen.title;
  frame.x = screen.x;
  frame.y = screen.y;
  frame.resize(screen.w, screen.h);
  frame.clipsContent = true;
  frame.fills = [];
  for (const node of screen.nodes) {
    if (node.type === 'TEXT') await addText(node, frame);
    else if (node.type === 'IMAGE') addImage(node, frame, images);
    else addRect(node, frame);
  }
  if (withRef && screen.reference && images[screen.reference]) addReference(screen, images);
  return frame;
}

// 프레임 바로 아래에 Unity가 그린 모습을 놓아 비교할 수 있게 해요.
function addReference(screen, images) {
  const rect = figma.createRectangle();
  rect.name = screen.id + ' Unity 스크린샷 (참고)';
  rect.x = screen.x;
  rect.y = screen.y + screen.h + 80;
  rect.resize(screen.w, screen.h);
  const image = figma.createImage(figma.base64Decode(images[screen.reference]));
  rect.fills = [{ type: 'IMAGE', imageHash: image.hash, scaleMode: 'FILL' }];
  rect.locked = true;
}

async function run(manifest, withRef) {
  const images = {};
  for (const item of manifest.images) images[item.key] = item.png;
  const page = figma.createPage();
  page.name = manifest.page;
  await figma.setCurrentPageAsync(page);
  const frames = [];
  for (const screen of manifest.screens) frames.push(await buildScreen(screen, images, withRef));
  figma.viewport.scrollAndZoomIntoView(frames);
  return '화면 ' + frames.length + '개를 "' + manifest.page + '" 페이지에 만들었어요.';
}

figma.ui.onmessage = async (msg) => {
  if (msg.type !== 'import') return;
  try {
    const text = await run(msg.manifest, msg.withRef);
    figma.ui.postMessage({ type: 'done', text });
  } catch (e) {
    figma.ui.postMessage({ type: 'done', text: '실패: ' + e.message });
  }
};
