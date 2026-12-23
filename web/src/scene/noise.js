// Seeded value noise: terrain shape and the tiling detail texture both come from here.
import * as THREE from 'three';
import { clamp } from './maths.js';

export const hash = (x, y) => {
  let bits = Math.imul(x, 374761393) + Math.imul(y, 668265263);
  bits = Math.imul(bits ^ (bits >>> 13), 1274126177);
  return ((bits ^ (bits >>> 16)) >>> 0) / 4294967295;
};
const fade = (t) => t * t * t * (t * (t * 6 - 15) + 10);
const wrap = (cell, period) => (period ? ((cell % period) + period) % period : cell);

export function noise(x, y, period = 0) {
  const cellX = Math.floor(x),
    cellY = Math.floor(y),
    fadeX = fade(x - cellX),
    fadeY = fade(y - cellY);
  const left = wrap(cellX, period),
    right = wrap(cellX + 1, period),
    near = wrap(cellY, period),
    far = wrap(cellY + 1, period);
  const alongNear = hash(left, near) + (hash(right, near) - hash(left, near)) * fadeX,
    alongFar = hash(left, far) + (hash(right, far) - hash(left, far)) * fadeX;
  return alongNear + (alongFar - alongNear) * fadeY;
}

/** Several octaves of noise, each twice as fine and half as strong as the one before. */
export function fbm(x, y, octaves = 5, period = 0) {
  let sum = 0,
    strength = 0.5,
    total = 0;
  for (let i = 0; i < octaves; i++) {
    sum += strength * noise(x, y, period);
    total += strength;
    strength *= 0.5;
    x *= 2;
    y *= 2;
    period *= 2;
  }
  return sum / total;
}

/** A random number generator that always gives the same sequence for the same seed. */
export function rng(seed) {
  return () => {
    seed = (seed + 0x6d2b79f5) | 0;
    let bits = Math.imul(seed ^ (seed >>> 15), 1 | seed);
    bits = (bits + Math.imul(bits ^ (bits >>> 7), 61 | bits)) ^ bits;
    return ((bits ^ (bits >>> 14)) >>> 0) / 4294967296;
  };
}

function tilingHeights(size) {
  const heights = new Float32Array(size * size);
  for (let y = 0; y < size; y++)
    for (let x = 0; x < size; x++) {
      const u = x / size,
        v = y / size;
      heights[y * size + x] =
        fbm(u * 8, v * 8, 6, 8) * 0.7 + Math.abs(fbm(u * 5 + 3, v * 5, 5, 5) - 0.5) * 0.9;
    }
  return heights;
}

/** Tiling: rg = surface slope, b = broad blotches, a = fine grain. */
export function detailTexture(size = 256) {
  const heights = tilingHeights(size),
    pixels = new Uint8Array(size * size * 4),
    byte = (value) => clamp(value, 0, 255),
    heightAt = (x, y) => heights[((y + size) % size) * size + ((x + size) % size)];
  for (let y = 0; y < size; y++)
    for (let x = 0; x < size; x++) {
      const i = (y * size + x) * 4;
      pixels[i] = byte(128 + (heightAt(x - 1, y) - heightAt(x + 1, y)) * 900);
      pixels[i + 1] = byte(128 + (heightAt(x, y - 1) - heightAt(x, y + 1)) * 900);
      pixels[i + 2] = byte((fbm((x / size) * 4, (y / size) * 4, 5, 4) - 0.5) * 520 + 128);
      pixels[i + 3] = byte((heightAt(x, y) - 0.45) * 480 + 128);
    }
  const texture = new THREE.DataTexture(pixels, size, size);
  texture.wrapS = texture.wrapT = THREE.RepeatWrapping;
  texture.magFilter = THREE.LinearFilter;
  texture.minFilter = THREE.LinearMipmapLinearFilter;
  texture.generateMipmaps = true;
  texture.anisotropy = 4;
  texture.needsUpdate = true;
  return texture;
}
