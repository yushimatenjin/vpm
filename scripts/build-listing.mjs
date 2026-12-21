#!/usr/bin/env node
/**
 * VPM Listing Builder (Zero-dependency Node.js)
 * - source.json の githubRepos から GitHub Releases の package.json アセットを収集
 * - VCC 100% 準拠の index.json と、Add to VCC ボタン付きの美しいポータル index.html を _site/ へ生成
 */

import fs from "node:fs";
import path from "node:path";

const sourcePath = path.resolve("source.json");
const outDir = path.resolve("_site");
const token = process.env.GITHUB_TOKEN || "";

async function fetchJson(url) {
  const headers = {
    Accept: "application/vnd.github+json",
    "User-Agent": "yushimatenjin-vpm-listing-builder"
  };
  if (token) headers.Authorization = `Bearer ${token}`;
  const res = await fetch(url, { headers });
  if (!res.ok) {
    throw new Error(`HTTP ${res.status} for ${url}`);
  }
  return res.json();
}

function escapeHtml(str) {
  return String(str || "")
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;");
}

function buildPortalHtml(source, listing) {
  const repoUrlEncoded = encodeURIComponent(source.url);
  const vccUrl = `vcc://vpm/addRepo?url=${repoUrlEncoded}`;
  const packageEntries = Object.entries(listing.packages || {});

  const cardsHtml = packageEntries.length === 0
    ? `<div class="empty">現在リリース公開待ちです。パッケージ側でタグ（例: v0.1.0）をリリースすると自動掲載されます。</div>`
    : packageEntries.map(([pkgName, pkgObj]) => {
        const versions = Object.keys(pkgObj.versions || {});
        const latestVer = versions[0];
        const latest = pkgObj.versions[latestVer];
        const docsUrl = latest.documentationUrl || source.infoLink?.url || "#";
        const ghPagesGuess = pkgName === "com.yushimatenjin.photo-guide"
          ? "https://yushimatenjin.github.io/vrc-photo-guide/"
          : docsUrl;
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
          <a class="btn-sm primary" href="${escapeHtml(ghPagesGuess)}">紹介ページ &amp; プレビュー</a>
          <a class="btn-sm" href="${escapeHtml(latest.changelogUrl || docsUrl)}">Releases</a>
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
      padding: 48px 20px 72px;
    }
    .wrap { max-width: 880px; margin: 0 auto; }
    .hero { text-align: center; margin-bottom: 40px; }
    h1 { margin: 0 0 10px; font-size: clamp(26px, 4.5vw, 38px); font-weight: 800; }
    .sub { color: #94a3b8; margin: 0 auto 24px; max-width: 620px; }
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
    .grid { display: grid; gap: 16px; }
    .card {
      background: rgba(15,23,42,0.78); border: 1px solid rgba(56,232,255,0.22);
      border-radius: 16px; padding: 20px 22px;
    }
    .card-head { display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; }
    .card h2 { margin: 0; font-size: 20px; }
    .pkg-id { font-family: monospace; font-size: 12px; color: #94a3b8; margin-top: 2px; }
    .ver {
      background: rgba(56,232,255,0.14); border: 1px solid rgba(56,232,255,0.4); color: #38E8FF;
      padding: 4px 10px; border-radius: 999px; font-size: 12px; font-weight: 700;
    }
    .desc { color: #cbd5e1; font-size: 14px; margin: 12px 0 16px; }
    .links { display: flex; gap: 10px; flex-wrap: wrap; }
    .btn-sm {
      padding: 8px 14px; border-radius: 10px; font-size: 13px; font-weight: 700; text-decoration: none;
      color: #f1f5f9; background: rgba(255,255,255,0.07); border: 1px solid rgba(255,255,255,0.16);
    }
    .btn-sm.primary { background: rgba(56,232,255,0.16); border-color: rgba(56,232,255,0.5); color: #38E8FF; }
    .empty { text-align: center; padding: 32px; color: #94a3b8; background: rgba(15,23,42,0.6); border-radius: 14px; }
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

async function main() {
  const source = JSON.parse(fs.readFileSync(sourcePath, "utf8"));
  const packages = {};

  for (const repo of source.githubRepos || []) {
    console.log(`Fetching releases for ${repo}...`);
    try {
      const releases = await fetchJson(`https://api.github.com/repos/${repo}/releases?per_page=50`);
      for (const rel of releases) {
        if (rel.draft) continue;
        const pkgAsset = (rel.assets || []).find((a) => a.name === "package.json");
        if (!pkgAsset) continue;
        const pkgJson = await fetchJson(pkgAsset.browser_download_url);
        if (!pkgJson.name || !pkgJson.version) continue;

        if (!packages[pkgJson.name]) {
          packages[pkgJson.name] = { versions: {} };
        }
        packages[pkgJson.name].versions[pkgJson.version] = pkgJson;
      }
    } catch (err) {
      console.warn(`[warn] Skipping ${repo}: ${err.message}`);
    }
  }

  const listing = {
    name: source.name,
    author: source.author?.name || "yushimatenjin",
    url: source.url,
    id: source.id,
    packages
  };

  fs.mkdirSync(outDir, { recursive: true });
  fs.writeFileSync(path.join(outDir, "index.json"), JSON.stringify(listing, null, 2), "utf8");
  fs.writeFileSync(path.join(outDir, "index.html"), buildPortalHtml(source, listing), "utf8");
  console.log(`Built VPM listing (${Object.keys(packages).length} packages) -> ${outDir}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
