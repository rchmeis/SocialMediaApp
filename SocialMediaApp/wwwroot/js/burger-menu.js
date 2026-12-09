"use strict";

window.addEventListener("DOMContentLoaded", () => {
  const toggleBtn = document.getElementById("sidebar-toggle");
  const closeBtn = document.getElementById("sidebar-close");
  const sidebar = document.getElementById("app-sidebar");
  const backdrop = document.getElementById("sidebar-backdrop");
  
  if (toggleBtn && sidebar && backdrop) {
    const setMenuOpen = (isOpen) => {
      sidebar.classList.toggle("is-open", isOpen);
      backdrop.classList.toggle("is-open", isOpen);
      toggleBtn.setAttribute("aria-expanded", String(isOpen));
      document.body.style.overflow = isOpen ? "hidden" : "";
    };
  
    toggleBtn.addEventListener("click", () => {
      const isCurrentlyOpen = sidebar.classList.contains("is-open");
      setMenuOpen(!isCurrentlyOpen);
    });
  
    closeBtn?.addEventListener("click", () => setMenuOpen(false));
    backdrop.addEventListener("click", () => setMenuOpen(false));
  
    document.addEventListener("keydown", (event) => {
      if (event.key === "Escape" && sidebar.classList.contains("is-open")) {
        setMenuOpen(false);
        toggleBtn.focus();
      }
    });
  
    window.matchMedia("(min-width: 768px)").addEventListener("change", (event) => {
      if (event.matches) {
        setMenuOpen(false);
      }
    });
  }
});

