#!/usr/bin/env node
/**
 * VRMC_vrm_animation 1.0 準拠の .vrma (GLB) ポーズファイルを自動生成するスクリプト。
 * 生成先: docs/photo-guide/assets/poses/*.vrma
 */

import fs from "node:fs";
import path from "node:path";

const outDir = path.resolve("docs/photo-guide/assets/poses");
fs.mkdirSync(outDir, { recursive: true });

// ボーン階層定義（標準 Humanoid T-Pose 相対位置）
const BONES = [
  { name: "hips",          parent: -1, pos: [0, 0.90, 0] },
  { name: "spine",         parent: 0,  pos: [0, 0.10, 0] },
  { name: "chest",         parent: 1,  pos: [0, 0.14, 0] },
  { name: "neck",          parent: 2,  pos: [0, 0.18, 0] },
  { name: "head",          parent: 3,  pos: [0, 0.08, 0] },
  { name: "leftUpperArm",  parent: 2,  pos: [0.13, 0.15, 0] },
  { name: "leftLowerArm",  parent: 5,  pos: [0.22, 0, 0] },
  { name: "rightUpperArm", parent: 2,  pos: [-0.13, 0.15, 0] },
  { name: "rightLowerArm", parent: 7,  pos: [-0.22, 0, 0] },
  { name: "leftUpperLeg",  parent: 0,  pos: [0.09, -0.04, 0] },
  { name: "leftLowerLeg",  parent: 9,  pos: [0, -0.38, 0] },
  { name: "rightUpperLeg", parent: 0,  pos: [-0.09, -0.04, 0] },
  { name: "rightLowerLeg", parent: 11, pos: [0, -0.38, 0] }
];

// XYZ Euler (deg) -> Quaternion [x, y, z, w]
function eulerDegToQuat(dx, dy, dz) {
  const rx = (dx * Math.PI) / 360;
  const ry = (dy * Math.PI) / 360;
  const rz = (dz * Math.PI) / 360;
  const cx = Math.cos(rx), sx = Math.sin(rx);
  const cy = Math.cos(ry), sy = Math.sin(ry);
  const cz = Math.cos(rz), sz = Math.sin(rz);
  return [
    sx * cy * cz + cx * sy * sz,
    cx * sy * cz - sx * cy * sz,
    cx * cy * sz + sx * sy * cx * 0 + cx * cy * sz - sx * sy * cz ? (cx * cy * sz - sx * sy * cz) : 0,
    cx * cy * cz - sx * sy * sz
  ];
}

// 正確な XYZ intrinsic Euler -> Quaternion
function eulerToQuat(dx, dy, dz) {
  const x = (dx * Math.PI) / 180;
  const y = (dy * Math.PI) / 180;
  const z = (dz * Math.PI) / 180;
  const c1 = Math.cos(x / 2), s1 = Math.sin(x / 2);
  const c2 = Math.cos(y / 2), s2 = Math.sin(y / 2);
  const c3 = Math.cos(z / 2), s3 = Math.sin(z / 2);
  return [
    s1 * c2 * c3 + c1 * s2 * s3,
    c1 * s2 * c3 - s1 * c2 * s3,
    c1 * c2 * s3 + s1 * s2 * c3,
    c1 * c2 * c3 - s1 * s2 * s3
  ];
}

function buildVrmaGlb(poseName, poseDef) {
  const nodes = BONES.map((b, i) => {
    const children = BONES.map((c, idx) => (c.parent === i ? idx : -1)).filter((idx) => idx >= 0);
    const node = { name: b.name, translation: b.pos };
    if (children.length > 0) node.children = children;
    return node;
  });

  const humanBones = {};
  BONES.forEach((b, i) => { humanBones[b.name] = { node: i }; });

  // BIN チャンク用バッファ収集
  const binChunks = [];
  let byteOffset = 0;
  const bufferViews = [];
  const accessors = [];

  function pushFloatArray(arr, type, count, withMinMax = false) {
    const f32 = new Float32Array(arr);
    const buf = Buffer.from(f32.buffer);
    const viewIndex = bufferViews.length;
    bufferViews.push({ buffer: 0, byteOffset, byteLength: buf.byteLength });
    binChunks.push(buf);
    byteOffset += buf.byteLength;

    const acc = {
      bufferView: viewIndex,
      componentType: 5126, // FLOAT
      count,
      type
    };
    if (withMinMax) {
      acc.min = [Math.min(...arr)];
      acc.max = [Math.max(...arr)];
    }
    const accIndex = accessors.length;
    accessors.push(acc);
    return accIndex;
  }

  // 時間軸: 2キーフレーム (0.0s, 1.0s) でループ静止ポーズ
  const timeAcc = pushFloatArray([0.0, 1.0], "SCALAR", 2, true);

  const channels = [];
  const samplers = [];

  // hips translation (立ちポーズでは省略して VRM 本来の立ち位置・正面を維持)
  if (poseDef.hipsTranslation) {
    const hipsPos = poseDef.hipsTranslation;
    const hipsTransAcc = pushFloatArray([...hipsPos, ...hipsPos], "VEC3", 2);
    samplers.push({ input: timeAcc, interpolation: "LINEAR", output: hipsTransAcc });
    channels.push({ sampler: samplers.length - 1, target: { node: 0, path: "translation" } });
  }

  // 各ボーンの回転
  BONES.forEach((b, idx) => {
    const rotDeg = (poseDef.rotations && poseDef.rotations[b.name]) || [0, 0, 0];
    const q = eulerToQuat(rotDeg[0], rotDeg[1], rotDeg[2]);
    const rotAcc = pushFloatArray([...q, ...q], "VEC4", 2);
    samplers.push({ input: timeAcc, interpolation: "LINEAR", output: rotAcc });
    channels.push({ sampler: samplers.length - 1, target: { node: idx, path: "rotation" } });
  });

  const binBuf = Buffer.concat(binChunks);
  const binPad = (4 - (binBuf.byteLength % 4)) % 4;
  const paddedBin = binPad > 0 ? Buffer.concat([binBuf, Buffer.alloc(binPad)]) : binBuf;

  const gltf = {
    asset: { version: "2.0", generator: "yushimatenjin-vrma-generator" },
    extensionsUsed: ["VRMC_vrm_animation"],
    extensions: {
      VRMC_vrm_animation: {
        specVersion: "1.0",
        humanoid: { humanBones }
      }
    },
    scene: 0,
    scenes: [{ nodes: [0] }],
    nodes,
    animations: [{ name: poseName, channels, samplers }],
    buffers: [{ byteLength: paddedBin.byteLength }],
    bufferViews,
    accessors
  };

  let jsonBuf = Buffer.from(JSON.stringify(gltf), "utf8");
  const jsonPad = (4 - (jsonBuf.byteLength % 4)) % 4;
  if (jsonPad > 0) jsonBuf = Buffer.concat([jsonBuf, Buffer.alloc(jsonPad, 0x20)]);

  const totalLength = 12 + 8 + jsonBuf.byteLength + 8 + paddedBin.byteLength;
  const header = Buffer.alloc(12);
  header.write("glTF", 0, 4, "ascii");
  header.writeUInt32LE(2, 4);
  header.writeUInt32LE(totalLength, 8);

  const jsonChunkHeader = Buffer.alloc(8);
  jsonChunkHeader.writeUInt32LE(jsonBuf.byteLength, 0);
  jsonChunkHeader.write("JSON", 4, 4, "ascii");

  const binChunkHeader = Buffer.alloc(8);
  binChunkHeader.writeUInt32LE(paddedBin.byteLength, 0);
  binChunkHeader.write("BIN\0", 4, 4, "ascii");

  return Buffer.concat([header, jsonChunkHeader, jsonBuf, binChunkHeader, paddedBin]);
}

// === 6種の VRMA ポーズ定義（全ポーズ正面軸を統一） ===
const POSES = {
  stand: {
    rotations: {
      hips: [0, 0, 0],
      spine: [0, 0, 0],
      head: [0, 0, 0],
      leftUpperArm: [0, 0, -68],
      leftLowerArm: [0, -8, -8],
      rightUpperArm: [0, 0, 68],
      rightLowerArm: [0, 8, 8]
    }
  },
  selfie: {
    rotations: {
      hips: [0, 0, 0],
      spine: [0, 0, 0],
      head: [2, 0, -5],
      leftUpperArm: [0, 0, -66],
      leftLowerArm: [0, -12, -8],
      rightUpperArm: [-42, 0, 48],
      rightLowerArm: [-78, 12, 12]
    }
  },
  sleep_supine: {
    hipsTranslation: [0, 0.14, 0],
    rotations: {
      hips: [-90, 0, 0],
      head: [4, 0, 0],
      leftUpperArm: [8, 0, -58],
      leftLowerArm: [12, -20, -12],
      rightUpperArm: [8, 0, 58],
      rightLowerArm: [12, 20, 12],
      leftUpperLeg: [4, 0, -4],
      rightUpperLeg: [4, 0, 4]
    }
  },
  sleep_side_left: {
    hipsTranslation: [0, 0.16, 0],
    rotations: {
      // X=-90°で仰向けにしてから、体の長軸(ローカルY)で+90°寝返り（正面軸ズレゼロ）
      hips: [-90, 90, 0],
      spine: [6, 0, 0],
      head: [6, 0, -4],
      leftUpperArm: [-24, 0, -44],
      leftLowerArm: [-46, -18, 0],
      rightUpperArm: [-18, 0, 52],
      rightLowerArm: [-40, 18, 0],
      leftUpperLeg: [-22, 0, -4],
      leftLowerLeg: [34, 0, 0],
      rightUpperLeg: [-30, 0, 4],
      rightLowerLeg: [44, 0, 0]
    }
  },
  sleep_side_right: {
    hipsTranslation: [0, 0.16, 0],
    rotations: {
      // X=-90°で仰向けにしてから、体の長軸(ローカルY)で-90°寝返り（正面軸ズレゼロ）
      hips: [-90, -90, 0],
      spine: [6, 0, 0],
      head: [6, 0, 4],
      leftUpperArm: [-18, 0, -52],
      leftLowerArm: [-40, -18, 0],
      rightUpperArm: [-24, 0, 44],
      rightLowerArm: [-46, 18, 0],
      leftUpperLeg: [-30, 0, -4],
      leftLowerLeg: [44, 0, 0],
      rightUpperLeg: [-22, 0, 4],
      rightLowerLeg: [34, 0, 0]
    }
  },
  sleep_prone: {
    hipsTranslation: [0, 0.14, 0],
    rotations: {
      // X=-90°で仰向けにしてから、体の長軸(ローカルY)で180°寝返り（頭と足の向きを維持）
      hips: [-90, 180, 0],
      head: [-10, 24, 0],
      leftUpperArm: [-32, 0, -54],
      leftLowerArm: [-52, -20, 0],
      rightUpperArm: [-32, 0, 54],
      rightLowerArm: [-52, 20, 0],
      leftUpperLeg: [4, 0, -4],
      rightUpperLeg: [4, 0, 4]
    }
  }
};

for (const [name, def] of Object.entries(POSES)) {
  const glb = buildVrmaGlb(name, def);
  const outPath = path.join(outDir, `${name}.vrma`);
  fs.writeFileSync(outPath, glb);
  console.log(`Generated ${name}.vrma (${glb.byteLength} bytes)`);
}
