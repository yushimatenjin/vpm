#!/usr/bin/env node
/**
 * yushimatenjin VPM All-in-One Site & Package Builder
 * - packages/* の各 VPM パッケージを自動 zip 化 + SHA-256 算出 -> zips/<name>-<version>.zip
 * - VCC 準拠の index.json と、エディトリアル × テクニカル調の index.html をルート直下へ出力
 */

import crypto from "node:crypto";
import { execFileSync } from "node:child_process";
import fs from "node:fs";
import path from "node:path";

const rootDir = process.cwd();
const sourcePath = path.join(rootDir, "source.json");
const packagesDir = path.join(rootDir, "packages");
const docsDir = path.join(rootDir, "docs");
const outDir = rootDir;
const zipsDir = path.join(outDir, "zips");

function escapeHtml(str) {
  return String(str || "")
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;");
}

function createZip(srcDir, destZip) {
  if (fs.existsSync(destZip)) fs.unlinkSync(destZip);
  if (process.platform === "win32") {
    execFileSync(
      "pwsh",
      ["-NoProfile", "-Command", `Compress-Archive -Path '${srcDir}\\*' -DestinationPath '${destZip}' -Force`],
      { stdio: "inherit" }
    );
  } else {
    execFileSync("zip", ["-r", destZip, "."], { cwd: srcDir, stdio: "inherit" });
  }
}

function sha256File(filePath) {
  const hash = crypto.createHash("sha256");
  hash.update(fs.readFileSync(filePath));
  return hash.digest("hex");
}

function copyDirRecursive(src, dst) {
  if (!fs.existsSync(src)) return;
  fs.mkdirSync(dst, { recursive: true });
  for (const entry of fs.readdirSync(src, { withFileTypes: true })) {
    const s = path.join(src, entry.name);
    const d = path.join(dst, entry.name);
    if (entry.isDirectory()) copyDirRecursive(s, d);
    else fs.copyFileSync(s, d);
  }
}

function buildPortalHtml(source, listing) {
  const repoUrlEncoded = encodeURIComponent(source.url);
  const vccUrl = `vcc://vpm/addRepo?url=${repoUrlEncoded}`;
  const packageEntries = Object.entries(listing.packages || {});

  const rowsHtml = packageEntries.map(([pkgName, pkgObj], idx) => {
    const versions = Object.keys(pkgObj.versions || {});
    const latestVer = versions[0];
    const latest = pkgObj.versions[latestVer];
    const num = String(idx + 1).padStart(2, "0");
    const docsLink = latest.documentationUrl || "./photo-guide/";
    const deps = Object.keys(latest.vpmDependencies || {}).join(" / ");
    return `
      <article class="pkg-row">
        <div class="pkg-num">${num}</div>
        <div class="pkg-main">
          <div class="pkg-title-line">
            <h2>${escapeHtml(latest.displayName || pkgName)}</h2>
            <span class="mono ver">v${escapeHtml(latestVer)}</span>
          </div>
          <div class="mono pkg-id">${escapeHtml(pkgName)}</div>
          <p class="desc">${escapeHtml(latest.description || "")}</p>
          <div class="meta-line mono">Unity ${escapeHtml(latest.unity || "2022.3")} · ${escapeHtml(deps)}</div>
        </div>
        <div class="pkg-actions">
          <a class="link-btn" href="./photo-guide/demo.html">3D デモ (Rキー) ↗</a>
          <a class="link-btn muted" href="${escapeHtml(docsLink)}">ドキュメント</a>
          <a class="link-btn muted" href="./zips/${escapeHtml(pkgName)}-${escapeHtml(latestVer)}.zip">ZIP (.zip)</a>
        </div>
      </article>`;
  }).join("\n");

  return `<!DOCTYPE html>
<html lang="ja">
<head>
  <meta charset="UTF-8"/>
  <meta name="viewport" content="width=device-width, initial-scale=1.0"/>
  <title>${escapeHtml(source.name)}</title>
  <link rel="preconnect" href="https://fonts.googleapis.com"/>
  <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin/>
  <link href="https://fonts.googleapis.com/css2?family=IBM+Plex+Mono:wght@400;500;600&family=Noto+Sans+JP:wght@400;500;700&display=swap" rel="stylesheet"/>
  <style>
    :root {
      --bg: #F7F6F2;
      --fg: #111111;
      --muted: #5C5B57;
      --line: #D8D6CF;
      --accent: #D9381E;
      --surface: #EFECE5;
    }
    * { box-sizing: border-box; }
    body {
      margin: 0;
      background: var(--bg);
      color: var(--fg);
      font-family: 'Noto Sans JP', sans-serif;
      line-height: 1.7;
      -webkit-font-smoothing: antialiased;
    }
    .mono { font-family: 'IBM Plex Mono', ui-monospace, SFMono-Regular, monospace; }
    .wrap { max-width: 960px; margin: 0 auto; padding: 32px 24px 96px; }

    .topbar {
      display: flex; justify-content: space-between; align-items: center;
      padding-bottom: 16px; border-bottom: 1px solid var(--fg); font-size: 12px; letter-spacing: 0.04em;
    }
    .topbar a { color: var(--fg); text-decoration: none; }
    .topbar a:hover { color: var(--accent); }
    .status-dot {
      display: inline-block; width: 7px; height: 7px; border-radius: 50%;
      background: var(--accent); margin-right: 8px; vertical-align: middle;
    }

    .hero {
      padding: 64px 0 48px;
      border-bottom: 1px solid var(--line);
    }
    .kicker { font-size: 12px; color: var(--muted); text-transform: uppercase; letter-spacing: 0.08em; margin-bottom: 14px; }
    h1 {
      margin: 0 0 20px;
      font-size: clamp(32px, 5vw, 52px);
      font-weight: 700;
      line-height: 1.15;
      letter-spacing: -0.02em;
    }
    .lead { margin: 0 0 32px; max-width: 600px; color: var(--muted); font-size: 15px; }

    .install-bar {
      display: grid;
      grid-template-columns: auto 1fr auto;
      gap: 0;
      border: 1px solid var(--fg);
      background: #FFFFFF;
      max-width: 720px;
    }
    .vcc-btn {
      display: inline-flex; align-items: center; justify-content: center;
      padding: 13px 22px; background: var(--fg); color: var(--bg);
      text-decoration: none; font-weight: 700; font-size: 13px; letter-spacing: 0.03em;
      white-space: nowrap;
    }
    .vcc-btn:hover { background: var(--accent); }
    .url-field {
      padding: 13px 16px; font-size: 13px; color: var(--fg);
      overflow-x: auto; white-space: nowrap; display: flex; align-items: center;
    }
    .copy-btn {
      border: none; border-left: 1px solid var(--line); background: transparent;
      padding: 0 16px; cursor: pointer; font-size: 12px; color: var(--muted);
    }
    .copy-btn:hover { color: var(--fg); background: var(--surface); }

    .section-head {
      display: flex; justify-content: space-between; align-items: baseline;
      padding: 40px 0 14px; border-bottom: 1px solid var(--fg);
    }
    .section-head h2 { margin: 0; font-size: 13px; letter-spacing: 0.08em; text-transform: uppercase; }
    .section-head span { font-size: 12px; color: var(--muted); }

    .pkg-row {
      display: grid;
      grid-template-columns: 56px 1fr 168px;
      gap: 24px;
      padding: 28px 0;
      border-bottom: 1px solid var(--line);
      align-items: start;
    }
    .pkg-num { font-family: 'IBM Plex Mono', monospace; font-size: 13px; color: var(--muted); padding-top: 4px; }
    .pkg-title-line { display: flex; align-items: baseline; gap: 12px; flex-wrap: wrap; }
    .pkg-main h2 { margin: 0; font-size: 21px; font-weight: 700; letter-spacing: -0.01em; }
    .ver { font-size: 12px; color: var(--accent); font-weight: 600; }
    .pkg-id { font-size: 12px; color: var(--muted); margin-top: 2px; }
    .desc { margin: 12px 0 10px; font-size: 14px; color: #2B2B29; }
    .meta-line { font-size: 11px; color: var(--muted); }

    .pkg-actions { display: flex; flex-direction: column; gap: 8px; align-items: flex-end; }
    .link-btn {
      display: inline-block; width: 100%; text-align: center;
      padding: 9px 12px; border: 1px solid var(--fg); color: var(--fg);
      text-decoration: none; font-size: 12px; font-weight: 500;
    }
    .link-btn:hover { background: var(--fg); color: var(--bg); }
    .link-btn.muted { border-color: var(--line); color: var(--muted); }
    .link-btn.muted:hover { border-color: var(--fg); background: transparent; color: var(--fg); }

    footer {
      margin-top: 56px; padding-top: 20px; border-top: 1px solid var(--line);
      display: flex; justify-content: space-between; font-size: 12px; color: var(--muted); flex-wrap: wrap; gap: 12px;
    }
    footer a { color: var(--fg); text-decoration: none; }

    @media (max-width: 720px) {
      .install-bar { grid-template-columns: 1fr; }
      .copy-btn { border-left: none; border-top: 1px solid var(--line); padding: 10px; }
      .pkg-row { grid-template-columns: 1fr; gap: 12px; }
      .pkg-actions { flex-direction: row; align-items: stretch; }
    }
  </style>
</head>
<body>
  <div class="wrap">
    <nav class="topbar mono">
      <div><span class="status-dot"></span>YUSHIMATENJIN / VPM</div>
      <div><a href="./index.json">index.json</a> · <a href="https://github.com/yushimatenjin/vpm">GitHub</a></div>
    </nav>

    <header class="hero">
      <div class="kicker mono">VRChat Package Manager Repository · ${packageEntries.length} Packages</div>
      <h1>yushimatenjin<br/>VPM Repository</h1>
      <p class="lead">
        VRChat Creator Companion (VCC) 向けの非破壊ツール群。写真撮影の構図ガイド、アバター操作ギミック、VR睡眠サポート、lilToon 明るさ調整ツールをそれぞれ独立パッケージとして配布しています。
      </p>
      <div class="install-bar">
        <a class="vcc-btn" href="${vccUrl}">Add to VCC</a>
        <div class="url-field mono" id="repoUrl">${escapeHtml(source.url)}</div>
        <button class="copy-btn mono" onclick="copyUrl(this)">COPY</button>
      </div>
    </header>

    <section>
      <div class="section-head">
        <h2 class="mono">Packages Index</h2>
        <span class="mono">Modular Avatar / NDMF</span>
      </div>
      ${rowsHtml}
    </section>

    <footer class="mono">
      <div>com.yushimatenjin.vpm · MIT License</div>
      <div><a href="https://github.com/yushimatenjin/vpm">github.com/yushimatenjin/vpm</a></div>
    </footer>
  </div>

  <script>
    function copyUrl(btn) {
      const text = document.getElementById('repoUrl').textContent.trim();
      navigator.clipboard?.writeText(text);
      btn.textContent = 'COPIED';
      setTimeout(() => { btn.textContent = 'COPY'; }, 1400);
    }
  </script>
</body>
</html>`;
}

function main() {
  const source = JSON.parse(fs.readFileSync(sourcePath, "utf8"));
  const baseUrl = source.url.replace(/\/index\.json$/, "");

  fs.mkdirSync(zipsDir, { recursive: true });

  const packages = {};

  if (fs.existsSync(packagesDir)) {
    for (const entry of fs.readdirSync(packagesDir, { withFileTypes: true })) {
      if (!entry.isDirectory()) continue;
      const pkgDir = path.join(packagesDir, entry.name);
      const pkgJsonPath = path.join(pkgDir, "package.json");
      if (!fs.existsSync(pkgJsonPath)) continue;

      const pkg = JSON.parse(fs.readFileSync(pkgJsonPath, "utf8"));
      const zipName = `${pkg.name}-${pkg.version}.zip`;
      const zipPath = path.join(zipsDir, zipName);

      console.log(`Packing ${pkg.name}@${pkg.version} -> ${zipName}`);
      createZip(pkgDir, zipPath);
      const sha = sha256File(zipPath);

      const publishedPkg = {
        ...pkg,
        url: `${baseUrl}/zips/${zipName}`,
        zipSHA256: sha
      };

      if (!packages[pkg.name]) packages[pkg.name] = { versions: {} };
      packages[pkg.name].versions[pkg.version] = publishedPkg;
    }
  }

  copyDirRecursive(docsDir, outDir);

  const listing = {
    name: source.name,
    author: source.author?.name || "yushimatenjin",
    url: source.url,
    id: source.id,
    packages
  };

  fs.writeFileSync(path.join(outDir, "index.json"), JSON.stringify(listing, null, 2), "utf8");
  fs.writeFileSync(path.join(outDir, "index.html"), buildPortalHtml(source, listing), "utf8");
  fs.writeFileSync(path.join(outDir, ".nojekyll"), "", "utf8");
  console.log(`Built all-in-one VPM site (${Object.keys(packages).length} package(s)) -> ${outDir}`);
}

main();
