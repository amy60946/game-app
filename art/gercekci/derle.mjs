// Önizlemeyi derler: node derle.mjs   (three ve esbuild tanitim-site/node_modules'tan)
import { createRequire } from 'module'; import path from 'path'; import fs from 'fs'; import { fileURLToPath } from 'url';
const B = path.dirname(fileURLToPath(import.meta.url)), K = path.resolve(B, '../../..'), N = K + '/tanitim-site/node_modules', O = K + '/onizleme-gercekci/site';
const es = createRequire(N + '/')('esbuild'); await es.build({ entryPoints: [B + '/sahne/ana.js'], bundle: true, minify: !process.argv.includes('--acik'), format: 'iife', target: 'es2020', outfile: O + '/sahne.js', nodePaths: [N], loader: { '.glsl': 'text' }, logLevel: 'warning' });
fs.copyFileSync(B + '/sahne/index.html', O + '/index.html'); console.log('sahne.js', Math.round(fs.statSync(O + '/sahne.js').size / 1024), 'KB');
