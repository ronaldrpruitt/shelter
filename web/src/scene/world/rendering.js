// Turns the scene into a picture: the renderer, the glow, the colours, and fewer pixels on slow phones.
import * as THREE from 'three';
import { EffectComposer } from 'three/addons/postprocessing/EffectComposer.js';
import { OutputPass } from 'three/addons/postprocessing/OutputPass.js';
import { RenderPass } from 'three/addons/postprocessing/RenderPass.js';
import { ShaderPass } from 'three/addons/postprocessing/ShaderPass.js';
import { UnrealBloomPass } from 'three/addons/postprocessing/UnrealBloomPass.js';
import { Signs } from '../crew/signs.js';
import { lerp } from '../maths.js';
import { GRADE_FRAGMENT, GRADE_VERTEX } from '../shaders/grade.glsl.js';

const SHADOWS_EVERY = 0.12, // seconds between drawing shadows when nothing much has moved
  GOOD_FRAME = 0.016, // seconds
  SLOW_FRAME = 0.03,
  JUDGE_EVERY = 4; // seconds

export function makeRenderer(canvas) {
  const renderer = new THREE.WebGLRenderer({
    canvas,
    antialias: false,
    powerPreference: 'high-performance',
  });
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFSoftShadowMap;
  renderer.shadowMap.autoUpdate = false;
  renderer.toneMapping = THREE.AgXToneMapping;
  renderer.toneMappingExposure = 0.98;
  return renderer;
}

export class Rendering {
  constructor(world) {
    this.world = world;
    const { renderer, scene, camera } = world,
      target = new THREE.WebGLRenderTarget(4, 4, { type: THREE.HalfFloatType, samples: 4 });
    this.bloom = new UnrealBloomPass(new THREE.Vector2(4, 4), 0.22, 0.6, 1.3);
    this.grade = new ShaderPass({
      uniforms: { tDiffuse: { value: null }, t: { value: 0 } },
      vertexShader: GRADE_VERTEX,
      fragmentShader: GRADE_FRAGMENT,
    });
    this.composer = new EffectComposer(renderer, target);
    for (const pass of [new RenderPass(scene, camera), this.bloom, new OutputPass(), this.grade])
      this.composer.addPass(pass);
    this.signs = new Signs(world);
    /** Most pixels to draw for each point of the screen. */
    this.quality = 2;
    this.untilShadows = 0;
    this.averageFrame = GOOD_FRAME;
    this.sinceJudged = 0;
  }

  resize() {
    const width = innerWidth,
      height = innerHeight,
      density = Math.min(devicePixelRatio || 1, this.quality),
      { renderer, camera, puffs, rig } = this.world;
    renderer.setPixelRatio(density);
    renderer.setSize(width, height, false);
    this.composer.setPixelRatio(density);
    this.composer.setSize(width, height);
    this.bloom.resolution?.set((width * density) / 2, (height * density) / 2);
    camera.aspect = width / height;
    puffs.mat.uniforms.uH.value = height * density * 1.37;
    rig.shiftLens(true);
  }

  draw(dt) {
    const { world } = this;
    this.grade.uniforms.t.value = world.clock % 7;
    this.untilShadows -= dt;
    if (world.shadowsDirty || this.untilShadows < 0) {
      world.renderer.shadowMap.needsUpdate = true;
      world.shadowsDirty = false;
      this.untilShadows = SHADOWS_EVERY;
    }
    this.composer.render(dt);
    this.signs.draw();
    this.watchSpeed(dt);
  }

  /** Slow phones get fewer pixels, then no bloom, rather than a slideshow. */
  watchSpeed(dt) {
    if (dt > 0.2) return;
    this.averageFrame = lerp(this.averageFrame, dt, 0.03);
    this.sinceJudged += dt;
    if (this.sinceJudged < JUDGE_EVERY || this.averageFrame < SLOW_FRAME) return;
    this.sinceJudged = 0;
    this.averageFrame = GOOD_FRAME;
    if (this.quality > 1) {
      this.quality = Math.max(1, this.quality - 0.4);
      this.resize();
    } else this.bloom.enabled = false;
  }
}
