document.addEventListener("click", (e) => {
  const existing = document.getElementById("mermaid-zoom-overlay");
  if (existing) {
    if (e.target === existing || e.target.id === "mermaid-zoom-close") {
      existing.remove();
    }
    return;
  }

  const mermaidEl = e.target.closest(".mermaid");
  if (!mermaidEl) return;

  const svg = mermaidEl.shadowRoot
    ? mermaidEl.shadowRoot.querySelector("svg")
    : mermaidEl.querySelector("svg");
  if (!svg) return;

  const overlay = document.createElement("div");
  overlay.id = "mermaid-zoom-overlay";

  const box = document.createElement("div");
  box.id = "mermaid-zoom-box";

  const closeBtn = document.createElement("button");
  closeBtn.id = "mermaid-zoom-close";
  closeBtn.textContent = "✕";
  closeBtn.setAttribute("aria-label", "Close diagram");

  const clone = svg.cloneNode(true);
  clone.removeAttribute("width");
  clone.removeAttribute("height");
  clone.style.maxWidth = "none";
  clone.style.width = "100%";
  clone.style.height = "auto";
  clone.style.maxHeight = "82vh";

  box.appendChild(closeBtn);
  box.appendChild(clone);
  overlay.appendChild(box);
  document.body.appendChild(overlay);
});

document.addEventListener("keydown", (e) => {
  if (e.key === "Escape") {
    document.getElementById("mermaid-zoom-overlay")?.remove();
  }
});
