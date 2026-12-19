// Builds preview.html: the game's wormhole shader (Shaders\Wormhole\WormholeField.hlsli, unchanged) running live in a browser
// on the game's own cloud noise. Drag to look round, wheel to move. Exposure and bloom are guesses at the game's.
//   node build.js <SpaceEngineers2 folder> <output.html>
const fs = require('fs'), path = require('path');
const [game, out] = process.argv.slice(2);
const dds = fs.readFileSync(path.join(game, 'VRage/GameData/Engine/Assets/Textures/RenderSystem/Cloud/cloud_noiseA.dds'));
const n = 128, noise = Buffer.alloc(n ** 3);
for (let i = 0; i < noise.length; i++) noise[i] = dds[128 + i * 4 + 2];       // B,G,R,A on disk: red
const field = fs.readFileSync(path.join(__dirname, '../../Shaders/Wormhole/WormholeField.hlsli'), 'utf8');
const page = fs.readFileSync(path.join(__dirname, 'preview.template.html'), 'utf8');
fs.writeFileSync(out, page.replace('/*FIELD*/', () => field).replace('/*NOISE*/', () => noise.toString('base64')));
console.log(out, (fs.statSync(out).size / 1e6).toFixed(1) + ' MB');
