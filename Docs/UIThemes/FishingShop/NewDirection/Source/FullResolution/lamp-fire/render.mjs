import { copyFileSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';
import { createFrame, painterFor, composite, hex } from '../../../../../.local-tools/pixelfx/src/core/index.js';
import { encodePNG } from '../../../../../.local-tools/pixelfx/tools/lib/png.mjs';

const folder = dirname(fileURLToPath(import.meta.url));
const project = resolve(folder, '../../../../..');
const ffmpeg = process.env.FFMPEG_PATH || join(project, '.local-tools/earshot/ffmpeg/ffmpeg.exe');
const lamp = join(folder, '..', 'lamp-unlit-new-transparent.png');
const scale = 3;
const width = 64;
const height = 72;
const frameWidth = width * scale;
const frameHeight = height * scale;
const origin = { x: 32, y: 65 };
const placement = { x: 536, y: 653 };
const fps = 20;
const count = 40;
const columns = 8;
const colors = ['#a55e2c', '#d28a40', '#efad55', '#ffd082', '#ffe4af'].map(hex);
const amber = hex('#de8d42');
const tau = 2 * Math.PI;

function renderFrame(index) {
  const phase = (index % count) * tau / count;
  const flicker = Math.sin(phase * 3 + 0.6) * 0.65 + Math.sin(phase * 5 - 0.3) * 0.35;
  const length = 38 + 2.8 * Math.sin(phase * 2 + 0.5) + 1.6 * flicker;
  const sway = 2.65 * Math.sin(phase) + 1.4 * Math.sin(phase * 3 + 1.1);
  const frame = createFrame(width, height);
  const painter = painterFor(frame).place(origin.x, origin.y);

  // A small warm reflection within the glass. Its falloff ends well before the metal guard.
  for (let y = -56; y <= 5; y++) {
    for (let x = -26; x <= 26; x++) {
      const distance = Math.hypot((x - 0.25 * sway) / 25, (y + 24) / 30);
      if (distance < 1) {
        painter.blend(x, y, amber, (0.17 + 0.015 * flicker) * (1 - distance) ** 1.35);
      }
    }
  }

  // Heat travels toward the tip. Inner tongues have staggered heights and share a steady root.
  const tongues = [
    { heightRatio: 1, widthRatio: 1, root: 0 },
    { heightRatio: 0.92, widthRatio: 0.86, root: 0 },
    { heightRatio: 0.75, widthRatio: 0.69, root: 0 },
    { heightRatio: 0.55, widthRatio: 0.51, root: 1 },
    { heightRatio: 0.33, widthRatio: 0.31, root: 2 },
  ];
  tongues.forEach((tongue, layer) => {
    const tip = length * tongue.heightRatio + tongue.root;
    for (let row = tongue.root; row <= Math.round(tip); row++) {
      const u = Math.min(1, (row - tongue.root) / (tip - tongue.root));
      const v = Math.min(1, row / length);
      const swell = Math.min(1, (row - tongue.root + 1.8) / 8);
      const halfWidth = (10.5 - 0.35 * flicker) * tongue.widthRatio * swell * (1 - u) ** 0.69;
      const curl = v ** 1.45 * (sway + 1.9 * Math.sin(v * 7.2 - 3 * phase));
      const center = curl + (layer > 1 ? 0.8 * Math.sin(phase * 2 + v * 4) * v : 0);
      const lo = Math.round(center - halfWidth);
      const hi = Math.round(center + halfWidth);
      for (let x = lo; x <= hi; x++) {
        painter.px(x, -row, colors[layer]);
      }
    }
  });
  painter.px(0, 0, colors[2]);
  return composite(frame, Buffer.alloc(width * height * 4));
}

function enlarge(frame) {
  const result = Buffer.alloc(frameWidth * frameHeight * 4);
  for (let y = 0; y < frameHeight; y++) {
    for (let x = 0; x < frameWidth; x++) {
      const source = (Math.floor(y / scale) * width + Math.floor(x / scale)) * 4;
      frame.copy(result, (y * frameWidth + x) * 4, source, source + 4);
    }
  }
  return result;
}

function assertFrame(frame) {
  function alphaAt(x, y) {
    return frame[(y * width + x) * 4 + 3];
  }
  if (alphaAt(origin.x, origin.y) !== 255) throw new Error('The flame detached from the wick.');
  for (let x = 0; x < width; x++) {
    if (alphaAt(x, 0) || alphaAt(x, height - 1)) throw new Error('Glow touched the cell edge.');
  }
  for (let y = 0; y < height; y++) {
    if (alphaAt(0, y) || alphaAt(width - 1, y)) throw new Error('Glow touched the cell edge.');
  }
}

const frames = Array.from({ length: count }, (_, index) => renderFrame(index));
frames.forEach(assertFrame);
if (!frames[0].equals(renderFrame(count)) || frames[0].equals(frames[10])) {
  throw new Error('The flame must move and return to its starting pose.');
}
const rows = Math.ceil(count / columns);
const sheetWidth = frameWidth * columns;
const sheetHeight = frameHeight * rows;
const sheet = Buffer.alloc(sheetWidth * sheetHeight * 4);
const enlarged = frames.map(enlarge);
enlarged.forEach((frame, index) => {
  const column = index % columns;
  const row = Math.floor(index / columns);
  for (let y = 0; y < frameHeight; y++) {
    const target = ((row * frameHeight + y) * sheetWidth + column * frameWidth) * 4;
    frame.copy(sheet, target, y * frameWidth * 4, (y + 1) * frameWidth * 4);
  }
});
writeFileSync(join(folder, 'lamp-fire-sheet.png'), encodePNG(sheetWidth, sheetHeight, sheet));
writeFileSync(join(folder, 'lamp-fire.json'), JSON.stringify({
  image: 'lamp-fire-sheet.png',
  lampReference: '../lamp-unlit-new-transparent.png',
  lampCanvas: { width: 1268, height: 1240 },
  frame: { width: frameWidth, height: frameHeight, count, columns, rows, order: 'left to right, top to bottom' },
  fps,
  loop: true,
  durationSeconds: count / fps,
  frameTopLeftOnLamp: placement,
  wickPixelOnLamp: { x: placement.x + scale * (origin.x + 0.5), y: placement.y + scale * (origin.y + 0.5) },
  unityPivotFromBottomLeft: { x: (origin.x + 0.5) / width, y: 1 - (origin.y + 0.5) / height },
  notes: 'Place each frame on top of the lamp. The internal glass reflection is on the flame layer. Frame 0 can serve as a static reduced-motion pose.',
  provenance: 'Original effect authored in the local PixelFX painter. See PixelFX-LICENSE.txt and PixelFX-NOTICE.md.',
}, null, 2) + '\n');
copyFileSync(join(project, '.local-tools/pixelfx/LICENSE'), join(folder, 'PixelFX-LICENSE.txt'));
copyFileSync(join(project, '.local-tools/pixelfx/NOTICE.md'), join(folder, 'PixelFX-NOTICE.md'));

function ffmpegRun(args, input) {
  const result = spawnSync(ffmpeg, ['-v', 'error', '-y', ...args], { input, maxBuffer: 128 * 1024 * 1024 });
  if (result.error || result.status !== 0) throw new Error(String(result.error || result.stderr));
  return result.stdout;
}

const view = { x: 376, y: 594, w: 512, h: 368 };
const croppedLamp = ffmpegRun([
  '-i', lamp, '-vf', `crop=${view.w}:${view.h}:${view.x}:${view.y}`,
  '-frames:v', '1', '-f', 'rawvideo', '-pix_fmt', 'rgba', 'pipe:1',
]);
const background = Buffer.alloc(view.w * view.h * 4);
for (let p = 0; p < background.length; p += 4) {
  const alpha = croppedLamp[p + 3] / 255;
  background[p] = Math.round(croppedLamp[p] * alpha + 27 * (1 - alpha));
  background[p + 1] = Math.round(croppedLamp[p + 1] * alpha + 20 * (1 - alpha));
  background[p + 2] = Math.round(croppedLamp[p + 2] * alpha + 16 * (1 - alpha));
  background[p + 3] = 255;
}
const previews = enlarged.map(frame => {
  const output = Buffer.from(background);
  for (let y = 0; y < frameHeight; y++) {
    for (let x = 0; x < frameWidth; x++) {
      const source = (y * frameWidth + x) * 4;
      const targetX = placement.x - view.x + x;
      const targetY = placement.y - view.y + y;
      const target = (targetY * view.w + targetX) * 4;
      const alpha = frame[source + 3] / 255;
      for (let c = 0; c < 3; c++) {
        output[target + c] = Math.round(frame[source + c] * alpha + output[target + c] * (1 - alpha));
      }
    }
  }
  return output;
});
writeFileSync(join(folder, 'lamp-fire-preview-still.png'), encodePNG(view.w, view.h, previews[0]));
ffmpegRun([
  '-f', 'rawvideo', '-pix_fmt', 'rgba', '-s', `${view.w}x${view.h}`, '-r', String(fps), '-i', 'pipe:0',
  '-filter_complex', 'split[a][b];[a]palettegen[p];[b][p]paletteuse=dither=none',
  '-loop', '0', join(folder, 'lamp-fire-preview.gif'),
], Buffer.concat(previews));
console.log(`Verified ${count} frames, a fixed wick, clear cell edges and a seamless loop.`);
