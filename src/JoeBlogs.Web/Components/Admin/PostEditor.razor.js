// Split view: keeps the preview's scroll position proportional to the Markdown
// textarea's, while the editor's content field has data-sync="on". Listens on the
// field (capture phase, as scroll does not bubble) so it survives Blazor swapping
// the textarea and preview in and out as the view mode changes.
export function attachScrollSync(field) {
    const onScroll = (event) => {
        const source = event.target;
        if (field.dataset.sync !== "on" || !(source instanceof HTMLTextAreaElement)) {
            return;
        }

        const preview = field.querySelector(".jb-admin-preview");
        if (!preview) {
            return;
        }

        const range = source.scrollHeight - source.clientHeight;
        const ratio = range > 0 ? source.scrollTop / range : 0;
        preview.scrollTop = ratio * (preview.scrollHeight - preview.clientHeight);
    };

    field.addEventListener("scroll", onScroll, true);
    return {
        dispose: () => field.removeEventListener("scroll", onScroll, true)
    };
}
