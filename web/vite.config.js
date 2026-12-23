import { defineConfig } from 'vite';
// Relative paths, so the build runs from any folder or host.
export default defineConfig({ base: './', build: { target: 'es2022', chunkSizeWarningLimit: 900, assetsInlineLimit: 0 } });
