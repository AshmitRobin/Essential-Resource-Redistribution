document.addEventListener('click', e => {
  const b = e.target.closest('[data-pw]');
  if (!b) return;
  const i = b.previousElementSibling;
  i.type = i.type === 'password' ? 'text' : 'password';
  b.textContent = i.type === 'password' ? 'Show' : 'Hide';
});

document.querySelectorAll('input[name=Role]').forEach(r =>
  r.addEventListener('change', () =>
    document.getElementById('orgField')?.classList.toggle('hidden', r.value !== 'Beneficiary')));

const boxes = [...document.querySelectorAll('.otp input')];
if (boxes.length) {
  const code = document.getElementById('Code');
  const sync = () => (code.value = boxes.map(b => b.value).join(''));
  boxes.forEach((b, i) => {
    b.addEventListener('input', () => {
      b.value = b.value.replace(/\D/g, '').slice(-1);
      if (b.value && boxes[i + 1]) boxes[i + 1].focus();
      sync();
    });
    b.addEventListener('keydown', e => {
      if (e.key === 'Backspace' && !b.value && boxes[i - 1]) boxes[i - 1].focus();
    });
    b.addEventListener('paste', e => {
      const d = (e.clipboardData.getData('text').match(/\d/g) || []).slice(0, 6);
      if (!d.length) return;
      e.preventDefault();
      d.forEach((c, j) => (boxes[j].value = c));
      boxes[Math.min(d.length, 5)].focus();
      sync();
    });
  });
  boxes[0].focus();
}

const resend = document.getElementById('resend');
if (resend) {
  let s = +resend.dataset.wait || 0;
  const tick = () => {
    resend.disabled = s > 0;
    resend.textContent = s > 0 ? `Resend code in ${s}s` : 'Resend code';
    if (s-- > 0) setTimeout(tick, 1000);
  };
  tick();
}

document.addEventListener('submit', e => {
  const msg = e.target.dataset?.confirm;
  if (msg && !confirm(msg)) e.preventDefault();
});
