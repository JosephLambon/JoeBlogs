// Split view: keeps the preview's scroll position proportional to the Markdown
// textarea's, while the editor's content field has data-sync="on". Listens on the
// field (capture phase, as scroll does not bubble) so it survives Blazor swapping
// the textarea and preview in and out as the view mode changes, and re-aligns when
// the preview's content changes (typing at the end keeps the end in view).
export function attachScrollSync(field) {
    const sync = () => {
        const source = field.querySelector("textarea");
        const preview = field.querySelector(".jb-admin-preview");
        if (field.dataset.sync !== "on" || !source || !preview) {
            return;
        }

        const range = source.scrollHeight - source.clientHeight;
        const ratio = range > 0 ? source.scrollTop / range : 0;
        preview.scrollTop = ratio * (preview.scrollHeight - preview.clientHeight);
    };

    const onScroll = (event) => {
        if (event.target instanceof HTMLTextAreaElement) {
            sync();
        }
    };

    const observer = new MutationObserver(sync);
    field.addEventListener("scroll", onScroll, true);
    observer.observe(field, { childList: true, subtree: true, characterData: true });
    return {
        dispose: () => {
            field.removeEventListener("scroll", onScroll, true);
            observer.disconnect();
        }
    };
}
