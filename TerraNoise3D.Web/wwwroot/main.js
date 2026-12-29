// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

import { dotnet } from './_framework/dotnet.js'
const canvas = document.getElementById('gameCanvas')
canvas.focus()
const ctx = canvas.getContext('2d')
const imgData = ctx.createImageData(800, 600)
const keysDown = new Set()

window.addEventListener('keydown', (e) => {keysDown.add(e.code); if (e.code ==='Space' || e.code.startsWith('Arrow')) {
    e.preventDefault()}

})
window.addEventListener('keyup', (e) => keysDown.delete(e.code))
window.addEventListener('blur', (e) => keysDown.clear())



const { setModuleImports, getAssemblyExports, getConfig } = await dotnet
    .withDiagnosticTracing(false)
    .withApplicationArgumentsFromQuery()
    .create();

setModuleImports('main.js', {
    isKeyDown: (code) => keysDown.has(code),
    blitFrame: (pixelView) => 
    {
        const src = pixelView.slice();
        const dst = imgData.data;
        for (let i = 0; i < dst.length; i += 4) {
            dst[i] = src[i + 2];
            dst[i + 1] = src[i + 1];
            dst[i + 2] = src[i];
            dst[i + 3] = 255;
        }
        ctx.putImageData(imgData, 0, 0);
    }
});

const config = getConfig();
const exports = await getAssemblyExports(config.mainAssemblyName);
await dotnet.run();
function loop(ms) {exports.WebGame.Tick(ms * 0.001); requestAnimationFrame(loop);}
requestAnimationFrame(loop);