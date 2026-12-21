#!/usr/bin/env node
/**
 * yushimatenjin VPM All-in-One Site & Package Builder
 * - packages/* の各 VPM パッケージを自動 zip 化 + SHA-256 算出 -> _site/zips/<name>-<version>.zip
 * - VCC 100% 準拠の _site/index.json を生成
 * - _site/index.html（Add to VCC ポータル）と docs/*（各ツール紹介 & ラジアルシミュレーター）を _site/ へ出力
 */

import crypto from "node:crypto";
import { execFileSync } from "node:child_process";
import fs from "node:fs";
import path from "node:path";

const rootDir = process.cwd();
const sourcePath = path.join(rootDir, "source.json");
const packagesDir = path.join(rootDir, "packages");
const docsDir = path.join(rootDir, "docs");
const outDir = path.join(rootDir, "_site");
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

  const cardsHtml = packageEntries.map(([pkgName, pkgObj]) => {
    const versions = Object.keys(pkgObj.versions || {});
    const latestVer = versions[0];
    const latest = pkgObj.versions[latestVer];
    const docsLink = latest.documentationUrl || "./photo-guide/";
    return `
      <div class="card">
        <div class="card-head">
          <div>
            <h2>${escapeHtml(latest.displayName || pkgName)}</h2>
            <div class="pkg-id">${escapeHtml(pkgName)}</div>
          </div>
          <span class="ver">v${escapeHtml(latestVer)}</span>
        </div>
        <p class="desc">${escapeHtml(latest.description || "")}</p>
        <div class="links">
          <a class="btn-sm primary" href="${escapeHtml(docsLink)}">紹介ページ &amp; ラジアルシミュレーター</a>
          <a class="btn-sm" href="./zips/${escapeHtml(pkgName)}-${escapeHtml(latestVer)}.zip">ZIP 直接ダウンロード</a>
          <a class="btn-sm" href="https://github.com/yushimatenjin/vpm">GitHub</a>
        </div>
      </div>`;
  }).join("\n");

  return `<!DOCTYPE html>
<html lang="ja">
<head>
  <meta charset="UTF-8"/>
  <meta name="viewport" content="width=device-width, initial-scale=1.0"/>
  <title>${escapeHtml(source.name)}</title>
  <link rel="preconnect" href="https://fonts.googleapis.com"/>
  <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin/>
  <link href="https://fonts.googleapis.com/css2?family=Noto+Sans+JP:wght@400;700;800&display=swap" rel="stylesheet"/>
  <style>
    * { box-sizing: border-box; }
    body {
      margin: 0; min-height: 100vh; font-family: 'Noto Sans JP', sans-serif; color: #f1f5f9;
      background: radial-gradient(circle at 30% 0%, #172544 0%, #080d18 60%, #050811 100%);
      padding: 48px 20px 72px; line-height: 1.7;
    }
    .wrap { max-width: 900px; margin: 0 auto; }
    .hero { text-align: center; margin-bottom: 42px; }
    h1 { margin: 0 0 10px; font-size: clamp(26px, 4.5vw, 40px); font-weight: 800; }
    .sub { color: #94a3b8; margin: 0 auto 24px; max-width: 640px; }
    .vcc-btn {
      display: inline-block; padding: 13px 26px; border-radius: 12px; font-weight: 800; text-decoration: none;
      background: linear-gradient(135deg, #38E8FF, #3b82f6); color: #04101d;
      box-shadow: 0 8px 28px rgba(56,232,255,0.28);
    }
    .url-box {
      margin: 18px auto 0; max-width: 560px; background: rgba(15,23,42,0.85);
      border: 1px solid rgba(56,232,255,0.25); border-radius: 10px; padding: 10px 14px;
      font-family: monospace; font-size: 13px; color: #38E8FF; word-break: break-all;
    }
    .grid { display: grid; gap: 18px; }
    .card {
      background: rgba(15,23,42,0.78); border: 1px solid rgba(56,232,255,0.24);
      border-radius: 18px; padding: 22px 24px;
    }
    .card-head { display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; }
    .card h2 { margin: 0; font-size: 20px; }
    .pkg-id { font-family: monospace; font-size: 12px; color: #94a3b8; margin-top: 2px; }
    .ver {
      background: rgba(56,232,255,0.14); border: 1px solid rgba(56,232,255,0.4); color: #38E8FF;
      padding: 4px 10px; border-radius: 999px; font-size: 12px; font-weight: 700;
    }
    .desc { color: #cbd5e1; font-size: 14px; margin: 12px 0 18px; }
    .links { display: flex; gap: 10px; flex-wrap: wrap; }
    .btn-sm {
      padding: 9px 15px; border-radius: 10px; font-size: 13px; font-weight: 700; text-decoration: none;
      color: #f1f5f9; background: rgba(255,255,255,0.07); border: 1px solid rgba(255,255,255,0.16);
    }
    .btn-sm.primary { background: rgba(56,232,255,0.16); border-color: rgba(56,232,255,0.5); color: #38E8FF; }
  </style>
</head>
<body>
  <div class="wrap">
    <header class="hero">
      <h1>${escapeHtml(source.name)}</h1>
      <p class="sub">${escapeHtml(source.description)}</p>
      <a class="vcc-btn" href="${vccUrl}">Add to VCC (VRChat Creator Companion)</a>
      <div class="url-box">${escapeHtml(source.url)}</div>
    </header>
    <main class="grid">
      ${cardsHtml}
    </main>
  </div>
</body>
</html>`;
}

function main() {
  const source = JSON.parse(fs.readFileSync(sourcePath, "utf8"));
  const baseUrl = source.url.replace(/\/index\.json$/, "");

  fs.rmSync(outDir, { recursive: true, force: true });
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

  // docs/* を _site/ へコピー（photo-guide 紹介ページ + ラジアルメニュー実寸シミュレーター）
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
  console.log(`Built all-in-one VPM site (${Object.keys(packages).length} package(s)) -> ${outDir}`);
}

main();
