window.pf = {
  copy: async (text) => {
    try {
      if (navigator.clipboard?.writeText) { await navigator.clipboard.writeText(text); return true; }
    } catch { /* fall through */ }
    try {
      const el = document.createElement('textarea');
      el.value = text; el.style.position = 'fixed'; el.style.opacity = '0';
      document.body.appendChild(el); el.select(); document.execCommand('copy'); el.remove();
      return true;
    } catch { return false; }
  },
  download: (filename, content) => {
    const blob = new Blob([content], { type: 'text/plain;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url; a.download = filename;
    document.body.appendChild(a); a.click(); a.remove();
    URL.revokeObjectURL(url);
  },
  syncScroll: (srcId, dstId) => {
    const s = document.getElementById(srcId), d = document.getElementById(dstId);
    if (s && d) { d.scrollTop = s.scrollTop; d.scrollLeft = s.scrollLeft; }
  }
};
