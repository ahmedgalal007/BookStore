// The pages work without this script. It saves people a tap and guards against double taps.

for (const button of document.querySelectorAll('[data-hide-with-script]')) {
  button.hidden = true;
}

for (const field of document.querySelectorAll('[data-submit-on-change]')) {
  field.addEventListener('change', () => field.form.requestSubmit());
}

document.addEventListener('submit', event => {
  const form = event.target;
  if (form.dataset.confirm && !window.confirm(form.dataset.confirm)) {
    event.preventDefault();
    return;
  }

  for (const button of form.querySelectorAll('button')) {
    button.disabled = true;
  }
});

// The browser can bring back a page as it was left, with its buttons off.
window.addEventListener('pageshow', event => {
  if (!event.persisted) return;
  for (const button of document.querySelectorAll('button:disabled')) {
    button.disabled = false;
  }
});
