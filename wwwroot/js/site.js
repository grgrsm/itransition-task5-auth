const byId = id => document.getElementById(id);
document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(el => new bootstrap.Tooltip(el, { trigger: 'hover focus' }));
document.querySelectorAll('[data-toggle]').forEach(button => button.addEventListener('click', () => {
  const input = byId(button.dataset.toggle);
  input.type = input.type === 'password' ? 'text' : 'password';
}));
document.querySelectorAll('time').forEach(t => { t.textContent = new Date(t.dateTime).toLocaleString(); });

const form = byId('bulk');
if (form) {
  const all = byId('all');
  const rows = [...form.querySelectorAll('.row-check')];
  // NOTE: toolbar buttons are only enabled or disabled, never hidden.
  const refresh = () => {
    const selected = rows.filter(r => r.checked);
    byId('block').disabled = !selected.some(r => r.dataset.status !== 'Blocked');
    byId('unblock').disabled = !selected.some(r => r.dataset.status === 'Blocked');
    byId('delete').disabled = selected.length === 0;
    byId('purge').disabled = !form.dataset.hasUnverified;
    all.checked = rows.length > 0 && selected.length === rows.length;
    all.indeterminate = selected.length > 0 && !all.checked;
  };
  all.addEventListener('change', () => { rows.forEach(r => { r.checked = all.checked; }); refresh(); });
  rows.forEach(r => r.addEventListener('change', refresh));
  // IMPORTANT: destructive actions go through a Bootstrap modal.
  ['delete', 'purge'].forEach(id => byId(id).addEventListener('click', () => {
    byId('confirm-ok').formAction = byId(id).dataset.action;
    bootstrap.Modal.getOrCreateInstance(byId('confirm')).show();
  }));
  // NOTA BENE: blocks duplicate submissions.
  let sent = false;
  form.addEventListener('submit', e => { if (sent) e.preventDefault(); sent = true; });
  refresh();
}
