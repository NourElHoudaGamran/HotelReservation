const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)");

for (const gallery of document.querySelectorAll("[data-room-carousel]")) {
    const slides = [...gallery.querySelectorAll("[data-room-slide]")];
    if (slides.length < 2) continue;

    const controls = gallery.querySelector("[data-room-controls]");
    const pause = gallery.querySelector("[data-room-pause]");
    let current = 0;
    let playing = !reducedMotion.matches;
    let visible = false;
    let hovered = false;
    let timer;

    function show(index) {
        slides[current].hidden = true;
        current = (index + slides.length) % slides.length;
        slides[current].hidden = false;
    }

    function schedule() {
        clearTimeout(timer);
        if (!playing || !visible || hovered || document.hidden ||
            gallery.contains(document.activeElement)) return;
        timer = setTimeout(() => {
            show(current + 1);
            schedule();
        }, 4200);
    }

    function updatePauseButton() {
        pause.textContent = playing ? "Ⅱ" : "▶";
        pause.setAttribute("aria-label", playing
            ? "Mettre le diaporama en pause"
            : "Relancer le diaporama");
    }

    gallery.querySelector("[data-room-prev]").addEventListener("click", () => show(current - 1));
    gallery.querySelector("[data-room-next]").addEventListener("click", () => show(current + 1));
    pause.addEventListener("click", () => {
        playing = !playing;
        updatePauseButton();
        schedule();
    });
    gallery.addEventListener("pointerenter", event => {
        hovered = event.pointerType === "mouse";
        schedule();
    });
    gallery.addEventListener("pointerleave", () => {
        hovered = false;
        schedule();
    });
    gallery.addEventListener("focusin", schedule);
    gallery.addEventListener("focusout", () => setTimeout(schedule, 0));
    document.addEventListener("visibilitychange", schedule);
    reducedMotion.addEventListener("change", () => {
        playing = !reducedMotion.matches;
        updatePauseButton();
        schedule();
    });

    const observer = new IntersectionObserver(([entry]) => {
        visible = entry.isIntersecting;
        schedule();
    }, { threshold: 0.25 });
    observer.observe(gallery);

    controls.hidden = false;
    updatePauseButton();
}
