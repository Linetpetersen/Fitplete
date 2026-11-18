// Android can pan the visual viewport while the layout viewport stays unchanged.
export function watch(root) {
    const viewport = window.visualViewport;
    let frame = 0;
    let disposed = false;

    function update() {
        frame = 0;
        if (!disposed) {
            root.style.setProperty("--workout-viewport-top", `${viewport?.offsetTop ?? 0}px`);
        }
    }

    function schedule() {
        if (!disposed && !frame) frame = requestAnimationFrame(update);
    }

    viewport?.addEventListener("resize", schedule);
    viewport?.addEventListener("scroll", schedule);
    window.addEventListener("resize", schedule);
    document.addEventListener("visibilitychange", schedule);
    update();

    return {
        dispose() {
            disposed = true;
            cancelAnimationFrame(frame);
            viewport?.removeEventListener("resize", schedule);
            viewport?.removeEventListener("scroll", schedule);
            window.removeEventListener("resize", schedule);
            document.removeEventListener("visibilitychange", schedule);
            root.style.removeProperty("--workout-viewport-top");
        }
    };
}
