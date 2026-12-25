// Adapted from bmz233/silksong-world-map @ fd82700a2bfb8e3a73fef93d4d6165942849b9cb (北墨舟_mokuto)
const glCanvas = document.getElementById('terrain');
let dragging = false, lx = 0, ly = 0, downX = 0, downY = 0;
function hitTestDoorway(clientX, clientY) {
  const rect = glCanvas.getBoundingClientRect();
  const cx = clientX - rect.left, cy = clientY - rect.top;
  let best = null, bestD = 1e9;
  for (const h of (engine._doorHits || [])) {
    if (Math.abs(cx - h.px) <= h.rx && Math.abs(cy - h.py) <= h.ry) {
      const dist = Math.hypot(cx - h.px, cy - h.py);
      if (dist < bestD) { bestD = dist; best = h.d; }
    }
  }
  return best;
}
function hitTestInterior(clientX, clientY) {
  const rect = glCanvas.getBoundingClientRect();
  const cx = clientX - rect.left, cy = clientY - rect.top;
  for (const h of (engine._intHits || [])) {
    if (Math.abs(cx - h.px) <= h.rx && Math.abs(cy - h.py) <= h.ry) return h.r;
  }
  return null;
}
function hitTestPin(clientX, clientY) {
  const rect = glCanvas.getBoundingClientRect();
  const cx = clientX - rect.left, cy = clientY - rect.top;
  let best = null, bestD = 1e9;
  for (const h of (engine._pinHits || [])) {
    const dist = Math.hypot(cx - h.px, cy - h.py);
    if (dist <= h.r && dist < bestD) { bestD = dist; best = h; }
  }
  return best;
}
glCanvas.addEventListener('mousedown', (e) => {
  if(e.button!==0)return;
  dragging = true; engine.isInteracting = true; engine._lastInteractAt = performance.now();
  lx = downX = e.clientX; ly = downY = e.clientY;
  glCanvas.classList.add('dragging');
});
window.addEventListener('mouseup', (e) => {
  if(!dragging || e.button!==0)return;
  const wasDrag = dragging && Math.hypot(e.clientX - downX, e.clientY - downY) >= 6;
  dragging = false; engine.isInteracting = false; engine._lastInteractAt = performance.now();
  glCanvas.classList.remove('dragging');
  if (!wasDrag && e.target === glCanvas) {
    const hit = hitTestDoorway(e.clientX, e.clientY);
    if (hit) {
      if (hit.mode === 'inline') engine.toggleInlineGroup(hit.subId);
      else if (hit.mode === 'return') engine.returnViaDoorway(hit);
      else engine.enterSubscene(hit.subId, hit.entry, hit.entryLx ?? null, hit.entryLy ?? null);
      return;
    }
    const ihit = hitTestInterior(e.clientX, e.clientY);
    if (ihit) {
      engine.focusRoom(ihit.id, false);
      return;
    }
    const phit = hitTestPin(e.clientX, e.clientY);
    if (phit) {
      if (phit.proxyDoor) {
        if (phit.proxyDoor.mode === 'inline') engine.toggleInlineGroup(phit.proxyDoor.subId, true);
        else engine.enterSubscene(phit.proxyDoor.subId, phit.proxyDoor.entry, phit.proxyDoor.entryLx ?? null, phit.proxyDoor.entryLy ?? null);
        return;
      }
      engine.camTarget.x = phit.wx;
      engine.camTarget.y = phit.wy;
      engine.camTarget.halfH = Math.min(engine.camTarget.halfH, 32.0);
      return;
    }
    // Single click on any spot -> smoothly center that exact world position in the viewport!
    const rect = glCanvas.getBoundingClientRect();
    const nx = (e.clientX - rect.left) / rect.width * 2 - 1;
    const ny = 1 - (e.clientY - rect.top) / rect.height * 2;
    const aspect = rect.width / Math.max(1, rect.height);
    engine.camTarget.x = engine.cam.x + nx * engine.cam.halfH * aspect;
    engine.camTarget.y = engine.cam.y + ny * engine.cam.halfH;
  }
});
window.addEventListener('mousemove', (e) => {
  const rect = glCanvas.getBoundingClientRect();
  const nx = (e.clientX - rect.left) / rect.width * 2 - 1;
  const ny = 1 - (e.clientY - rect.top) / rect.height * 2;
  const aspect = rect.width / Math.max(1, rect.height);
  engine.mouseWorld.x = engine.cam.x + nx * engine.cam.halfH * aspect;
  engine.mouseWorld.y = engine.cam.y + ny * engine.cam.halfH;
  engine.mouseWorld.active = true;
  if (!dragging) {
    const hit = hitTestDoorway(e.clientX, e.clientY);
    const ihit = hit ? null : hitTestInterior(e.clientX, e.clientY);
    const phit = (hit || ihit) ? null : hitTestPin(e.clientX, e.clientY);
    engine.hoveredDoor = hit;
    engine.hoveredInt = ihit;
    engine.hoveredPin = phit;
    glCanvas.style.cursor = (hit || ihit || phit) ? 'pointer' : 'grab';
    return;
  }
  engine._lastInteractAt = performance.now();
  const dx = e.clientX - lx, dy = e.clientY - ly;
  lx = e.clientX; ly = e.clientY;
  const uPerPx = (engine.cam.halfH * 2) / rect.height;
  engine.camTarget.x -= dx * uPerPx;
  engine.camTarget.y += dy * uPerPx;
});
glCanvas.addEventListener('mouseleave', () => { engine.mouseWorld.active = false; engine.hoveredDoor = null; });

glCanvas.addEventListener('wheel', (e) => {
  e.preventDefault();
  engine._lastInteractAt = performance.now();
  const rect = glCanvas.getBoundingClientRect();
  const nx = (e.clientX - rect.left) / rect.width * 2 - 1;
  const ny = 1 - (e.clientY - rect.top) / rect.height * 2;
  const aspect = rect.width / Math.max(1, rect.height);
  const wxBefore = engine.camTarget.x + nx * engine.camTarget.halfH * aspect;
  const wyBefore = engine.camTarget.y + ny * engine.camTarget.halfH;

  let dy = e.deltaY;
  if (e.deltaMode === 1) dy *= 16.0;
  else if (e.deltaMode === 2) dy *= 240.0;
  dy = Math.max(-75.0, Math.min(75.0, dy));
  const sens = e.ctrlKey ? 0.0052 : 0.0017;
  const factor = Math.exp(dy * sens);

  engine.camTarget.halfH = Math.max(5.0, Math.min(2600.0, engine.camTarget.halfH * factor));
  engine.camTarget.x = wxBefore - nx * engine.camTarget.halfH * aspect;
  engine.camTarget.y = wyBefore - ny * engine.camTarget.halfH;
}, { passive: false });

glCanvas.addEventListener('dblclick', (e) => {
  if (hitTestDoorway(e.clientX, e.clientY)) return;
  engine.camTarget.x = engine.mouseWorld.x;
  engine.camTarget.y = engine.mouseWorld.y;
  engine.camTarget.halfH = Math.max(12.0, engine.camTarget.halfH * 0.38);
});
// No webpage shortcuts or panels. Escape backs out of the current interior.
window.addEventListener('keydown', event => {
  if (event.key.startsWith('Arrow') || event.key==='Shift') {
    event.preventDefault();
    engine.keysHeld.add(event.key);
  } else if (event.key==='Escape') {
    if (engine.activeInterior) {
      engine.activeInterior=null;
      engine._suppressIntUntil=performance.now()+1800;
      engine.camTarget.halfH=Math.max(engine.camTarget.halfH,52);
    } else if(engine.layerId!=='main') engine.exitSubscene();
  }
});
window.addEventListener('keyup',event=>engine.keysHeld.delete(event.key));
window.addEventListener('blur',()=>{
  engine.keysHeld.clear();
  dragging=engine.isInteracting=false;
  glCanvas.classList.remove('dragging');
});
