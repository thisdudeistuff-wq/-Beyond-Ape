import { defineConfig } from 'vite';

const SEARCH = 'Beyond Ape, solo preview: a first-person horror game in the browser. Run on your knuckles by pushing off floors and walls, in the style of arm-swinging VR games, through a big lobby and three backrooms-like buildings with a monster in each. Dark, foggy, realistic 3D. Plays with a mouse and keyboard or two thumbs on a phone.';

export default defineConfig(({ mode }) => ({
  root: 'client',
  base: './',
  publicDir: 'public',
  plugins: mode === 'solo' ? [{ name: 'solo-page', transformIndexHtml: (h: string) => h.replace('</title>', `</title>\n<meta name="claude:search" content="${SEARCH}">`).replace(/<link rel="manifest"[^>]*>\n/, '') }] : [],
  build: { outDir: mode === 'solo' ? '../dist-solo' : '../dist', emptyOutDir: true, target: 'es2022', chunkSizeWarningLimit: 1500 },
  server: { host: true, port: 5173, proxy: { '/ws': { target: 'ws://localhost:8080', ws: true }, '/api': 'http://localhost:8080' } },
}));
