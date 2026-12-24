// What glows in the city: names in light tubes, the light they throw on the street, and the board with wanted people.
import * as THREE from 'three';

const PIXELS = 512;

function canvasTexture(width, height, draw) {
  const canvas = Object.assign(document.createElement('canvas'), { width, height });
  draw(canvas.getContext('2d'), width, height);
  const texture = new THREE.CanvasTexture(canvas);
  texture.colorSpace = THREE.SRGBColorSpace;
  texture.anisotropy = 8;
  return texture;
}

const own = (thing) => {
  thing.userData.isOwn = true;
  return thing;
};

/** Belongs to one visit: the texture and the material go with it. */
function glowing(texture, strength, options = {}) {
  const material = new THREE.MeshBasicMaterial({
    map: texture,
    transparent: true,
    depthWrite: false,
    fog: false,
    ...options,
  });
  material.color.setScalar(strength);
  return own(material);
}

export const plane = (width, height, material) =>
  new THREE.Mesh(own(new THREE.PlaneGeometry(width, height)), material);

/** A word in light tubes, `height` metres high. */
export function neon(word, colour, height) {
  const font = '600 150px "Avenir Next", "Segoe UI", Roboto, sans-serif',
    probe = document.createElement('canvas').getContext('2d');
  probe.font = font;
  probe.letterSpacing = '18px';
  const wide = Math.ceil(probe.measureText(word).width) + 110,
    high = 256;
  const texture = canvasTexture(wide, high, (context) => {
    Object.assign(context, { font, letterSpacing: '18px', textBaseline: 'middle', lineJoin: 'round' });
    context.strokeStyle = colour;
    for (const [blur, width] of [
      [46, 9],
      [20, 9],
    ]) {
      Object.assign(context, { shadowColor: colour, shadowBlur: blur, lineWidth: width });
      context.strokeText(word, 60, high / 2);
    }
    Object.assign(context, { shadowBlur: 0, lineWidth: 3, strokeStyle: '#fff' });
    context.strokeText(word, 60, high / 2);
  });
  return plane((height * wide) / high, height, glowing(texture, 2.1, { side: THREE.DoubleSide }));
}

/** Coloured light lying on the wet floor. */
export function glowOnFloor(colour, width, depth, strength = 0.5) {
  const texture = canvasTexture(128, 128, (context) => {
    const spread = context.createRadialGradient(64, 64, 0, 64, 64, 64);
    spread.addColorStop(0, colour);
    spread.addColorStop(1, '#000');
    context.fillStyle = spread;
    context.fillRect(0, 0, 128, 128);
  });
  const patch = plane(width, depth, glowing(texture, strength, { blending: THREE.AdditiveBlending }));
  patch.rotation.x = -Math.PI / 2;
  return patch;
}

const INK = '#ffcf9a',
  FAINT = '#a8653a';

function posterOn(context, { name, crew, pays }, x, y, wide, high) {
  context.strokeStyle = FAINT;
  context.lineWidth = 3;
  context.strokeRect(x, y, wide, high);
  // a head and shoulders under a hat: nobody has a good picture of them
  const middle = x + wide / 2;
  context.fillStyle = '#5a2c18';
  const blob = (...shape) => {
    context.beginPath();
    context.ellipse(...shape);
    context.fill();
  };
  blob(middle, y + high * 0.52, wide * 0.3, high * 0.14, 0, Math.PI, 0);
  blob(middle, y + high * 0.29, wide * 0.12, high * 0.1, 0, 0, 7);
  blob(middle, y + high * 0.2, wide * 0.25, high * 0.022, 0, 0, 7);
  context.fillRect(middle - wide * 0.12, y + high * 0.09, wide * 0.24, high * 0.11);
  context.textAlign = 'center';
  context.fillStyle = INK;
  context.font = `700 ${wide * 0.13}px sans-serif`;
  context.fillText(name, middle, y + high * 0.66, wide * 0.9);
  context.font = `500 ${wide * 0.08}px sans-serif`;
  context.fillText(crew, middle, y + high * 0.77, wide * 0.9);
  context.fillStyle = '#8fe3ff';
  context.font = `700 ${wide * 0.12}px sans-serif`;
  context.fillText(pays, middle, y + high * 0.92, wide * 0.9);
}

/** posters: [{ name, crew, pays }], four of them at most. */
export function wantedBoard(posters, width, height) {
  const texture = canvasTexture(
    PIXELS * 2,
    Math.round((PIXELS * 2 * height) / width),
    (context, wide, high) => {
      context.fillStyle = '#1a0d08';
      context.fillRect(0, 0, wide, high);
      context.fillStyle = '#ff9a4a';
      context.textAlign = 'center';
      context.font = `800 ${high * 0.14}px sans-serif`;
      context.letterSpacing = '20px';
      context.fillText('WANTED', wide / 2, high * 0.16);
      context.letterSpacing = '0px';
      const cell = wide / 4;
      posters.forEach((poster, i) =>
        posterOn(
          context,
          poster,
          (wide - posters.length * cell) / 2 + i * cell + 12,
          high * 0.24,
          cell - 24,
          high * 0.7,
        ),
      );
      context.fillStyle = 'rgba(0,0,0,.16)';
      for (let y = 0; y < high; y += 4) context.fillRect(0, y, wide, 1.5);
    },
  );
  return plane(width, height, glowing(texture, 1.25, { transparent: false, depthWrite: true }));
}
