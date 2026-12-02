// Port of AsciiDitherCanvas.tsx from the Figma project.
window.pfDither = (() => {
  const BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]];
  const PALETTES = {
    emerald: ['#071315', '#0F3D36', '#10B981', '#86EFAC'],
    indigo: ['#0B0E18', '#1E244D', '#6366F1', '#A5B4FC'],
    cyan: ['#07131B', '#123A4C', '#06B6D4', '#67E8F9'],
    amber: ['#141009', '#4A3413', '#D97706', '#FCD34D'],
  };
  const clamp = (v, a, b) => Math.max(a, Math.min(b, v));

  function hills(ctx, width, height) {
    const cell = 2, cols = Math.ceil(width / cell), rows = Math.ceil(height / cell);
    ctx.fillStyle = '#071516'; ctx.fillRect(0, 0, width, height);
    for (let y = 0; y < rows; y++) {
      const ny = y / rows;
      for (let x = 0; x < cols; x++) {
        const nx = x / cols;
        const peak = 0.64
          - Math.exp(-Math.pow((nx - 0.52) / 0.14, 2)) * 0.44
          - Math.exp(-Math.pow((nx - 0.36) / 0.1, 2)) * 0.22
          - Math.exp(-Math.pow((nx - 0.67) / 0.11, 2)) * 0.2;
        const hill1 = 0.72 + Math.sin(nx * Math.PI * 3.1 + 0.4) * 0.08;
        const hill2 = 0.84 + Math.cos(nx * Math.PI * 4.6 - 0.5) * 0.07;
        const c1 = Math.abs(nx - 0.12) < 0.022 * Math.max(0.2, Math.min(1, (ny - 0.2) * 2.2)) && ny > 0.2;
        const c2 = Math.abs(nx - 0.8) < 0.026 * Math.max(0.2, Math.min(1, (ny - 0.14) * 2.2)) && ny > 0.14;
        const c3 = Math.abs(nx - 0.91) < 0.018 * Math.max(0.2, Math.min(1, (ny - 0.32) * 2.4)) && ny > 0.32;
        const moonDist = Math.hypot((nx - 0.31) * (width / height), ny - 0.26);
        let intensity = 0.05 + (1 - ny) * 0.06, isMoon = false;
        if (moonDist < 0.055) { intensity = 1; isMoon = true; }
        else if (moonDist < 0.16) intensity += (1 - moonDist / 0.16) * 0.28;
        if (ny > peak) {
          const s = 0.34 + (1 - Math.abs(nx - 0.52) * 2.4) * 0.35 + (ny - peak) * 0.35;
          intensity = Math.max(intensity, Math.min(0.95, s));
        }
        if (ny > hill1) intensity = clamp(0.26 + Math.sin(nx * 14) * 0.1 + (ny - hill1) * 1.15, 0.18, 0.88);
        if (ny > hill2) intensity = clamp(0.42 + (1 - (ny - hill2) * 2.5) * 0.4, 0.25, 0.96);
        if (c1 || c2 || c3) intensity = (nx < 0.5 ? 0.52 : 0.44) + Math.sin(ny * 28 + nx * 40) * 0.12;
        const threshold = (BAYER[y & 3][x & 3] + 0.5) / 16;
        if (isMoon) { ctx.fillStyle = '#E2F9A8'; ctx.fillRect(x * cell, y * cell, cell, cell); }
        else if (intensity > threshold * 0.92 + 0.12) {
          ctx.fillStyle = intensity > 0.78 ? '#9CE06E' : intensity > 0.54 ? '#4FB864' : intensity > 0.34 ? '#1E724E' : '#0E3936';
          ctx.fillRect(x * cell, y * cell, cell, cell);
        }
      }
    }
  }

  function strip(ctx, width, height, accent, seed) {
    const p = PALETTES[accent] || PALETTES.emerald;
    const cell = 2, cols = Math.ceil(width / cell), rows = Math.ceil(height / cell);
    ctx.fillStyle = p[0]; ctx.fillRect(0, 0, width, height);
    for (let y = 0; y < rows; y++) {
      const ny = y / Math.max(1, rows);
      for (let x = 0; x < cols; x++) {
        const nx = x / Math.max(1, cols);
        const wave = 0.5 + 0.28 * Math.sin(nx * Math.PI * (2.5 + (seed % 3)) + seed)
          + 0.22 * Math.cos(ny * Math.PI * 2 + nx * 6 - seed * 0.7);
        const threshold = (BAYER[y & 3][x & 3] + 0.5) / 16;
        if (wave > threshold * 0.95) {
          ctx.fillStyle = wave > 0.76 ? p[3] : wave > 0.52 ? p[2] : p[1];
          ctx.fillRect(x * cell, y * cell, cell, cell);
        }
      }
    }
  }

  const observers = new WeakMap();

  function init(canvas, variant, accent, seed) {
    if (!canvas) return;
    dispose(canvas);
    const draw = () => {
      const r = canvas.getBoundingClientRect();
      if (!r.width || !r.height) return;
      const dpr = Math.min(window.devicePixelRatio || 1, 2);
      canvas.width = Math.round(r.width * dpr);
      canvas.height = Math.round(r.height * dpr);
      const ctx = canvas.getContext('2d');
      ctx.scale(dpr, dpr);
      if (variant === 'strip') strip(ctx, r.width, r.height, accent, seed);
      else hills(ctx, r.width, r.height);
    };
    draw();
    const ro = new ResizeObserver(draw);
    ro.observe(canvas);
    observers.set(canvas, ro);
  }

  function dispose(canvas) {
    const ro = canvas && observers.get(canvas);
    if (ro) { ro.disconnect(); observers.delete(canvas); }
  }

  return { init, dispose };
})();
