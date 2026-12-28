// The same paging action owns cancellation, retries and retention limits.
export function requestNextPage(event) {
  const panel = event.currentTarget;
  if (panel.scrollTop <= 0 || panel.scrollHeight - panel.scrollTop - panel.clientHeight > 2) return;
  const container = panel.matches('.omni-listbox-multi') ? panel.parentElement : panel;
  container?.querySelector(':scope > button[data-omni-load-next="true"]:enabled')?.click();
}
