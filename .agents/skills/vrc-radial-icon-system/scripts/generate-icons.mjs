#!/usr/bin/env node
/**
 * VRC Radial Icon System Generator
 * - オープンソースアイコン (Lucide 24x24 準拠 + lucide-static 対応) + Noto Sans JP ラベル
 * - 256x256 統一デザイン SVG + (任意) PNG + VRChat 8分割ラジアルメニュー実寸シミュレーター HTML を出力
 */

import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));

// === Design Tokens ===
const CATEGORIES = {
  photo:  { accent: "#38E8FF", glyph: "#ECFDFF", label: "構図・撮影" },
  avatar: { accent: "#B38CFF", glyph: "#F5F0FF", label: "アバター操作" },
  guide:  { accent: "#34E0A1", glyph: "#EBFFF6", label: "ガイド表示" },
  action: { accent: "#FFC44D", glyph: "#FFF9E6", label: "シャッター・実行" },
  sleep:  { accent: "#8B9CFF", glyph: "#F0F2FF", label: "VR睡眠・調光" },
  danger: { accent: "#9EADC7", glyph: "#F1F5F9", label: "解除・OFF" }
};

// Lucide Icons (ISC License) 24x24 viewBox 準拠のビルトイン定番グリフ集（オフライン即動作）
const BUILTIN_GLYPHS = {
  camera: `<path d="M14.5 4h-5L7 7H4a2 2 0 0 0-2 2v9a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V9a2 2 0 0 0-2-2h-3l-2.5-3z"/><circle cx="12" cy="13" r="3"/>`,
  "grid-3x3": `<rect width="18" height="18" x="3" y="3" rx="2"/><path d="M3 9h18"/><path d="M3 15h18"/><path d="M9 3v18"/><path d="M15 3v18"/>`,
  focus: `<circle cx="12" cy="12" r="3"/><path d="M3 7V5a2 2 0 0 1 2-2h2"/><path d="M17 3h2a2 2 0 0 1 2 2v2"/><path d="M21 17v2a2 2 0 0 1-2 2h-2"/><path d="M7 21H5a2 2 0 0 1-2-2v-2"/>`,
  smartphone: `<rect width="14" height="20" x="5" y="2" rx="2" ry="2"/><path d="M12 18h.01"/>`,
  monitor: `<rect width="20" height="14" x="2" y="5" rx="2"/><path d="M8 21h8"/><path d="M12 17v4"/>`,
  user: `<path d="M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/>`,
  users: `<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M22 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/>`,
  timer: `<line x1="10" x2="14" y1="2" y2="2"/><line x1="12" x2="15" y1="14" y2="11"/><circle cx="12" cy="14" r="8"/>`,
  sliders: `<line x1="4" x2="20" y1="21" y2="21"/><line x1="4" x2="20" y1="14" y2="14"/><line x1="4" x2="20" y1="7" y2="7"/><circle cx="9" cy="7" r="2"/><circle cx="15" cy="14" r="2"/><circle cx="10" cy="21" r="2"/>`,
  "circle-dot": `<circle cx="12" cy="12" r="10"/><circle cx="12" cy="12" r="5"/><circle cx="12" cy="12" r="1.5"/>`,
  ruler: `<path d="M6 3v18"/><path d="M6 7h5"/><path d="M6 12h8"/><path d="M6 17h5"/><circle cx="17" cy="12" r="2.5"/>`,
  "message-square": `<rect x="3" y="5" width="18" height="14" rx="3"/><path d="M7 10h10"/><path d="M7 14h6"/>`,
  smile: `<circle cx="12" cy="12" r="10"/><path d="M8 14s1.5 2 4 2 4-2 4-2"/><line x1="9" x2="9.01" y1="9" y2="9"/><line x1="15" x2="15.01" y1="9" y2="9"/>`,
  eye: `<path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7-10-7-10-7Z"/><circle cx="12" cy="12" r="3"/>`,
  "pause-circle": `<circle cx="12" cy="12" r="10"/><line x1="10" x2="10" y1="15" y2="9"/><line x1="14" x2="14" y1="15" y2="9"/>`,
  hand: `<path d="M18 11V6a2 2 0 0 0-2-2a2 2 0 0 0-2 2"/><path d="M14 10V4a2 2 0 0 0-2-2a2 2 0 0 0-2 2v2"/><path d="M10 10.5V6a2 2 0 0 0-2-2a2 2 0 0 0-2 2v8"/><path d="M18 8a2 2 0 1 1 4 0v6a8 8 0 0 1-8 8h-2c-2.8 0-4.5-.86-5.99-2.34l-3.6-3.6a2 2 0 0 1 2.83-2.82L7 15"/>`,
  moon: `<path d="M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z"/>`,
  lock: `<rect width="18" height="11" x="3" y="11" rx="2" ry="2"/><path d="M7 11V7a5 5 0 0 1 10 0v4"/>`,
  "sun-dim": `<circle cx="12" cy="12" r="4"/><path d="M12 4h.01"/><path d="M20 12h.01"/><path d="M12 20h.01"/><path d="M4 12h.01"/><path d="M17.657 6.343h.01"/><path d="M17.657 17.657h.01"/><path d="M6.343 17.657h.01"/><path d="M6.343 6.343h.01"/>`,
  bed: `<path d="M2 4v16"/><path d="M2 8h18a2 2 0 0 1 2 2v10"/><path d="M2 17h20"/><path d="M6 8v9"/>`,
  power: `<path d="M12 2v10"/><path d="M18.4 6.6a9 9 0 1 1-12.77.04"/>`,
  sparkles: `<path d="m12 3-1.9 5.8a2 2 0 0 1-1.3 1.3L3 12l5.8 1.9a2 2 0 0 1 1.3 1.3L12 21l1.9-5.8a2 2 0 0 1 1.3-1.3L21 12l-5.8-1.9a2 2 0 0 1-1.3-1.3Z"/>`
};

function parseArgs(argv) {
  const args = { manifest: "", out: "./generated-icons" };
  for (let i = 2; i < argv.length; i++) {
    if (argv[i] === "--manifest" && argv[i + 1]) args.manifest = argv[++i];
    else if (argv[i] === "--out" && argv[i + 1]) args.out = argv[++i];
  }
  return args;
}

function resolveLucideSvgInner(iconName) {
  // 1. lucide-static がインストールされていれば優先読み込み
  const lucidePath = path.join(__dirname, "node_modules", "lucide-static", "icons", `${iconName}.svg`);
  if (fs.existsSync(lucidePath)) {
    const raw = fs.readFileSync(lucidePath, "utf8");
    const match = raw.match(/<svg[^>]*>([\s\S]*?)<\/svg>/i);
    if (match) return match[1].trim();
  }
  // 2. ビルトイン定番グリフから取得
  if (BUILTIN_GLYPHS[iconName]) {
    return BUILTIN_GLYPHS[iconName];
  }
  console.warn(`[warn] Unknown icon "${iconName}", falling back to "sparkles".`);
  return BUILTIN_GLYPHS.sparkles;
}

function escapeXml(str) {
  return String(str)
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;");
}

function buildControlIndicator(controlType, accent) {
  if (controlType === "submenu") {
    // 右上に小さな階層遷移シェブロン
    return `
  <g transform="translate(194, 34)">
    <circle cx="14" cy="14" r="14" fill="#0A0F1C" fill-opacity="0.85" stroke="${accent}" stroke-width="2.5"/>
    <path d="M11 8 L18 14 L11 20" fill="none" stroke="${accent}" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"/>
  </g>`;
  }
  if (controlType === "radial") {
    // 右上に小さなラジアルダイヤルマーク
    return `
  <g transform="translate(194, 34)">
    <circle cx="14" cy="14" r="14" fill="#0A0F1C" fill-opacity="0.85" stroke="${accent}" stroke-width="2.5"/>
    <path d="M14 6 A8 8 0 1 1 6 14" fill="none" stroke="${accent}" stroke-width="3" stroke-linecap="round"/>
    <circle cx="14" cy="14" r="2.5" fill="${accent}"/>
  </g>`;
  }
  if (controlType === "button") {
    return `
  <g transform="translate(202, 42)">
    <circle cx="6" cy="6" r="6" fill="${accent}"/>
  </g>`;
  }
  return "";
}

function buildIconSvg(item) {
  const cat = CATEGORIES[item.category] || CATEGORIES.photo;
  const accent = item.accentColor || cat.accent;
  const glyphColor = cat.glyph;
  const innerGlyph = resolveLucideSvgInner(item.icon || "sparkles");
  const hasBadge = Boolean(item.badge && item.badge.trim().length > 0);

  // バッジあり: グリフを少し上へ / バッジなし: 中央に大きく配置
  const glyphScale = hasBadge ? 4.35 : 5.1;
  const glyphX = (256 - 24 * glyphScale) / 2;
  const glyphY = hasBadge ? 48 : (256 - 24 * glyphScale) / 2;

  const badgeSvg = hasBadge
    ? `
  <g transform="translate(128, 198)">
    <rect x="-74" y="-22" width="148" height="44" rx="22" fill="#070B14" fill-opacity="0.88" stroke="${accent}" stroke-opacity="0.65" stroke-width="2.5"/>
    <text x="0" y="9" text-anchor="middle"
      font-family="'Noto Sans JP', 'Hiragino Sans', 'Yu Gothic UI', sans-serif"
      font-weight="800" font-size="27" letter-spacing="0.5" fill="#FFFFFF">${escapeXml(item.badge)}</text>
  </g>`
    : "";

  const indicatorSvg = buildControlIndicator(item.controlType, accent);

  return `<?xml version="1.0" encoding="UTF-8"?>
<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">
  <defs>
    <linearGradient id="bgGrad_${item.id}" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0%" stop-color="#172036"/>
      <stop offset="100%" stop-color="#090E1A"/>
    </linearGradient>
    <radialGradient id="topGlow_${item.id}" cx="50%" cy="14%" r="70%">
      <stop offset="0%" stop-color="${accent}" stop-opacity="0.28"/>
      <stop offset="100%" stop-color="${accent}" stop-opacity="0"/>
    </radialGradient>
    <filter id="softGlow_${item.id}" x="-20%" y="-20%" width="140%" height="140%">
      <feGaussianBlur stdDeviation="4" result="blur"/>
      <feMerge>
        <feMergeNode in="blur"/>
        <feMergeNode in="SourceGraphic"/>
      </feMerge>
    </filter>
  </defs>

  <!-- 統一スクワークル角丸プレート -->
  <rect x="14" y="14" width="228" height="228" rx="52" fill="url(#bgGrad_${item.id})"/>
  <rect x="14" y="14" width="228" height="228" rx="52" fill="url(#topGlow_${item.id})"/>
  <rect x="17" y="17" width="222" height="222" rx="49" fill="none" stroke="${accent}" stroke-opacity="0.58" stroke-width="3.5"/>

  <!-- Lucide 準拠ベクターグリフ -->
  <g transform="translate(${glyphX.toFixed(1)}, ${glyphY.toFixed(1)}) scale(${glyphScale})"
     fill="none" stroke="${glyphColor}" stroke-width="2.1" stroke-linecap="round" stroke-linejoin="round"
     filter="url(#softGlow_${item.id})">
    ${innerGlyph}
  </g>
${badgeSvg}${indicatorSvg}
</svg>
`;
}

function buildRadialPreviewHtml(manifest, svgEntries) {
  const serialized = JSON.stringify(
    svgEntries.map((e) => ({
      id: e.item.id,
      label: e.item.label || e.item.id,
      badge: e.item.badge || "",
      category: e.item.category || "photo",
      controlType: e.item.controlType || "toggle",
      svg: e.svg
    }))
  );

  return `<!DOCTYPE html>
<html lang="ja">
<head>
  <meta charset="UTF-8"/>
  <meta name="viewport" content="width=device-width, initial-scale=1.0"/>
  <title>${escapeXml(manifest.title || "VRC Radial Icon System Preview")}</title>
  <link rel="preconnect" href="https://fonts.googleapis.com"/>
  <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin/>
  <link href="https://fonts.googleapis.com/css2?family=Noto+Sans+JP:wght@500;700;800&display=swap" rel="stylesheet"/>
  <style>
    :root { --bg: #0b101d; --fg: #f1f5f9; }
    * { box-sizing: border-box; }
    body {
      margin: 0; min-height: 100vh; font-family: 'Noto Sans JP', sans-serif;
      background: var(--bg); color: var(--fg); transition: background 0.25s;
      display: flex; flex-direction: column; align-items: center; padding: 28px 16px 48px;
    }
    body.env-day { background: linear-gradient(135deg, #d8ecff, #f6f9fc); color: #0f172a; }
    body.env-sunset { background: linear-gradient(135deg, #4b2345, #d97248 65%, #f5b971); color: #fff; }
    body.env-night { background: radial-gradient(circle at 50% 20%, #1c2744, #070a13 75%); color: #f1f5f9; }
    h1 { margin: 0 0 8px; font-size: 22px; }
    .toolbar { display: flex; gap: 8px; flex-wrap: wrap; justify-content: center; margin-bottom: 24px; }
    button {
      border: 1px solid rgba(255,255,255,0.22); background: rgba(15,23,42,0.75); color: #fff;
      padding: 8px 14px; border-radius: 999px; cursor: pointer; font-family: inherit; font-weight: 700; font-size: 13px;
    }
    button:hover { background: rgba(56,232,255,0.25); border-color: #38E8FF; }
    .radial-stage {
      position: relative; width: 420px; height: 420px; border-radius: 50%;
      background: rgba(8, 12, 22, 0.72); border: 2px solid rgba(56,232,255,0.35);
      box-shadow: 0 24px 64px rgba(0,0,0,0.45); margin-bottom: 32px;
    }
    .radial-center {
      position: absolute; left: 50%; top: 50%; transform: translate(-50%, -50%);
      width: 116px; height: 116px; border-radius: 50%; background: rgba(12,18,32,0.92);
      border: 2px solid rgba(255,255,255,0.18); display: flex; flex-direction: column;
      align-items: center; justify-content: center; text-align: center; font-size: 12px; font-weight: 700; color: #e2e8f0;
    }
    .radial-slot {
      position: absolute; width: 92px; transform: translate(-50%, -50%);
      display: flex; flex-direction: column; align-items: center; gap: 4px;
    }
    .radial-slot .icon-box { width: 68px; height: 68px; }
    .radial-slot .icon-box svg { width: 100%; height: 100%; display: block; }
    .radial-slot .slot-label {
      font-size: 11px; font-weight: 700; color: #fff; text-shadow: 0 1px 4px #000;
      white-space: nowrap;
    }
    .grid {
      display: grid; grid-template-columns: repeat(auto-fill, minmax(156px, 1fr));
      gap: 14px; width: 100%; max-width: 960px;
    }
    .card {
      background: rgba(15, 23, 42, 0.72); border: 1px solid rgba(255,255,255,0.12);
      border-radius: 16px; padding: 12px; display: flex; flex-direction: column; align-items: center; gap: 8px;
      color: #f8fafc;
    }
    .card .thumb { width: 96px; height: 96px; }
    .card .thumb svg { width: 100%; height: 100%; display: block; }
    .card .meta { font-size: 12px; font-weight: 700; text-align: center; }
    .card .sub { font-size: 10px; opacity: 0.72; }
  </style>
</head>
<body class="env-night">
  <h1>${escapeXml(manifest.title || "VRC Radial Icon System")}</h1>
  <div class="toolbar">
    <button onclick="document.body.className='env-day'">昼ワールド背景</button>
    <button onclick="document.body.className='env-sunset'">夕景・逆光背景</button>
    <button onclick="document.body.className='env-night'">夜ワールド背景</button>
    <button onclick="prevPage()">◀ 前の8項目</button>
    <button onclick="nextPage()">次の8項目 ▶</button>
  </div>

  <div class="radial-stage" id="radialStage">
    <div class="radial-center" id="radialCenter">VRChat<br/>Radial Menu</div>
  </div>

  <div class="grid" id="iconGrid"></div>

  <script>
    const ITEMS = ${serialized};
    let page = 0;
    const perPage = 8;

    function renderRadial() {
      const stage = document.getElementById('radialStage');
      stage.querySelectorAll('.radial-slot').forEach(el => el.remove());
      const start = page * perPage;
      const slice = ITEMS.slice(start, start + perPage);
      const radius = 148;
      slice.forEach((item, idx) => {
        const angle = (-Math.PI / 2) + (idx / Math.max(slice.length, 1)) * Math.PI * 2;
        const x = 210 + Math.cos(angle) * radius;
        const y = 210 + Math.sin(angle) * radius;
        const div = document.createElement('div');
        div.className = 'radial-slot';
        div.style.left = x + 'px';
        div.style.top = y + 'px';
        div.innerHTML = '<div class="icon-box">' + item.svg + '</div><div class="slot-label">' + item.label + '</div>';
        stage.appendChild(div);
      });
      document.getElementById('radialCenter').innerHTML =
        'Page ' + (page + 1) + ' / ' + Math.ceil(ITEMS.length / perPage) + '<br/>8-Way Radial';
    }

    function prevPage() {
      const pages = Math.ceil(ITEMS.length / perPage);
      page = (page - 1 + pages) % pages;
      renderRadial();
    }
    function nextPage() {
      const pages = Math.ceil(ITEMS.length / perPage);
      page = (page + 1) % pages;
      renderRadial();
    }

    function downloadPng(item) {
      const canvas = document.createElement('canvas');
      canvas.width = 256; canvas.height = 256;
      const ctx = canvas.getContext('2d');
      const img = new Image();
      const blob = new Blob([item.svg], { type: 'image/svg+xml;charset=utf-8' });
      const url = URL.createObjectURL(blob);
      img.onload = () => {
        ctx.drawImage(img, 0, 0, 256, 256);
        URL.revokeObjectURL(url);
        const a = document.createElement('a');
        a.download = item.id + '.png';
        a.href = canvas.toDataURL('image/png');
        a.click();
      };
      img.src = url;
    }

    const grid = document.getElementById('iconGrid');
    ITEMS.forEach(item => {
      const card = document.createElement('div');
      card.className = 'card';
      card.innerHTML =
        '<div class="thumb">' + item.svg + '</div>' +
        '<div class="meta">' + item.label + '</div>' +
        '<div class="sub">' + item.id + ' (' + item.category + ')</div>';
      const btn = document.createElement('button');
      btn.textContent = '256px PNG 保存';
      btn.onclick = () => downloadPng(item);
      card.appendChild(btn);
      grid.appendChild(card);
    });

    renderRadial();
  </script>
</body>
</html>`;
}

async function tryLoadResvg() {
  try {
    const mod = await import("@resvg/resvg-js");
    return mod.Resvg;
  } catch {
    return null;
  }
}

async function main() {
  const args = parseArgs(process.argv);
  if (!args.manifest) {
    console.error("Usage: node generate-icons.mjs --manifest <manifest.json> --out <outDir>");
    process.exit(1);
  }

  const manifestPath = path.resolve(args.manifest);
  const outDir = path.resolve(args.out);
  const svgDir = path.join(outDir, "svg");
  const pngDir = path.join(outDir, "png");

  const manifest = JSON.parse(fs.readFileSync(manifestPath, "utf8"));
  fs.mkdirSync(svgDir, { recursive: true });

  const Resvg = await tryLoadResvg();
  if (Resvg) fs.mkdirSync(pngDir, { recursive: true });

  const entries = [];
  for (const item of manifest.icons) {
    const svg = buildIconSvg(item);
    fs.writeFileSync(path.join(svgDir, `${item.id}.svg`), svg, "utf8");

    if (Resvg) {
      const resvg = new Resvg(svg, {
        fitTo: { mode: "width", value: 256 },
        font: { loadSystemFonts: true, defaultFontFamily: "Noto Sans JP" }
      });
      const pngData = resvg.render().asPng();
      fs.writeFileSync(path.join(pngDir, `${item.id}.png`), pngData);
    }

    entries.push({ item, svg });
  }

  const previewHtml = buildRadialPreviewHtml(manifest, entries);
  const previewPath = path.join(outDir, "radial-preview.html");
  fs.writeFileSync(previewPath, previewHtml, "utf8");

  console.log(`Generated ${entries.length} SVG icons -> ${svgDir}`);
  if (Resvg) {
    console.log(`Generated ${entries.length} PNG icons (256x256) -> ${pngDir}`);
  } else {
    console.log(`Tip: Run "npm install" in scripts/ for CLI PNG export, or open radial-preview.html to export PNGs.`);
  }
  console.log(`Radial menu simulator -> ${previewPath}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
