export function focusFirst(box) {
    box.querySelector("input, select, textarea, button, a[href]")?.focus();
}
