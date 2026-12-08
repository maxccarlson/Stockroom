const $ = (selector) => document.querySelector(selector);
const productDialog = $('#product-dialog');
let products = [];
let editingId = null;
let adjustingId = null;
let toastTimer;

async function request(url, options = {}) {
  const response = await fetch(url, { ...options, headers: { 'Content-Type': 'application/json', ...options.headers } });
  if (!response.ok) {
    let message = `${response.status} ${response.statusText}`;
    try { const body = await response.json(); message = body.message || Object.values(body.errors || {}).flat().join(' ') || message; } catch { }
    throw new Error(message);
  }
  return response.status === 204 ? null : response.json();
}

async function loadProducts() {
  const params = new URLSearchParams();
  if ($('#search').value.trim()) params.set('search', $('#search').value.trim());
  if ($('#low-only').checked) params.set('lowStock', 'true');
  try {
    products = await request(`/api/products?${params}`);
    renderProducts();
    const all = await request('/api/products');
    $('#item-count').textContent = all.length;
    $('#unit-count').textContent = all.reduce((sum, product) => sum + product.quantityOnHand, 0).toLocaleString();
    $('#low-count').textContent = all.filter((product) => product.quantityOnHand <= product.reorderLevel).length;
  } catch (error) {
    $('#products').innerHTML = `<tr><td colspan="7" class="empty">Could not load inventory. ${escapeHtml(error.message)}</td></tr>`;
    showToast('Inventory could not be loaded');
  }
}

function renderProducts() {
  $('#result-count').textContent = `${products.length} item${products.length === 1 ? '' : 's'}`;
  if (!products.length) {
    $('#products').innerHTML = '<tr><td colspan="7" class="empty">No items match. Add an item or change your search.</td></tr>';
    return;
  }
  $('#products').innerHTML = products.map((p) => {
    const low = p.quantityOnHand <= p.reorderLevel;
    return `<tr><td><span class="item-name">${escapeHtml(p.name)}</span>${p.description ? `<span class="item-description">${escapeHtml(p.description)}</span>` : ''}</td><td><span class="sku">${escapeHtml(p.sku)}</span></td><td>${escapeHtml(p.location || '—')}</td><td><span class="qty ${low ? 'low-qty' : ''}">${p.quantityOnHand.toLocaleString()} ${escapeHtml(p.unit)}</span></td><td>${p.reorderLevel.toLocaleString()} ${escapeHtml(p.unit)}</td><td><span class="badge ${low ? 'low' : ''}">${low ? 'Reorder' : 'In stock'}</span></td><td><div class="actions"><button class="small-action" data-action="adjust" data-id="${p.id}">Adjust</button><button class="small-action" data-action="history" data-id="${p.id}">History</button><button class="small-action" data-action="edit" data-id="${p.id}">Edit</button></div></td></tr>`;
  }).join('');
}

function escapeHtml(value) {
  return String(value).replace(/[&<>"']/g, (char) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[char]));
}

function showToast(message) {
  const toast = $('#toast'); toast.textContent = message; toast.classList.add('show');
  clearTimeout(toastTimer); toastTimer = setTimeout(() => toast.classList.remove('show'), 2600);
}

function openProduct(product = null) {
  editingId = product?.id ?? null;
  $('#dialog-title').textContent = editingId ? 'Edit item' : 'Add item';
  $('#quantity-field').hidden = Boolean(editingId);
  $('#form-error').textContent = '';
  const form = $('#product-form'); form.reset();
  if (product) {
    for (const [key, value] of Object.entries(product)) if (form.elements[key]) form.elements[key].value = value ?? '';
  } else {
    form.elements.unit.value = 'each';
  }
  productDialog.showModal();
}

$('#add-button').addEventListener('click', () => openProduct());
$('#search').addEventListener('input', debounce(loadProducts, 220));
$('#low-only').addEventListener('change', loadProducts);
$('#products').addEventListener('click', async (event) => {
  const button = event.target.closest('[data-action]'); if (!button) return;
  const id = Number(button.dataset.id), product = products.find((item) => item.id === id);
  if (button.dataset.action === 'edit') openProduct(product);
  if (button.dataset.action === 'adjust') {
    adjustingId = id; $('#adjust-item').textContent = `${product.name} · ${product.quantityOnHand} ${product.unit} currently on hand`;
    $('#adjust-error').textContent = ''; $('#adjust-form').reset(); $('#adjust-dialog').showModal();
  }
  if (button.dataset.action === 'history') await showHistory(product);
});

$('#product-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  const form = new FormData(event.currentTarget);
  const payload = Object.fromEntries(form.entries());
  payload.quantityOnHand = Number(payload.quantityOnHand || 0); payload.reorderLevel = Number(payload.reorderLevel);
  try {
    await request(editingId ? `/api/products/${editingId}` : '/api/products', { method: editingId ? 'PUT' : 'POST', body: JSON.stringify(payload) });
    productDialog.close(); await loadProducts(); showToast(editingId ? 'Item updated' : 'Item added');
  } catch (error) { $('#form-error').textContent = error.message; }
});

$('#adjust-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  const form = new FormData(event.currentTarget);
  try {
    await request(`/api/products/${adjustingId}/adjustments`, { method: 'POST', body: JSON.stringify({ change: Number(form.get('change')), reason: form.get('reason') }) });
    $('#adjust-dialog').close(); await loadProducts(); showToast('Stock adjustment recorded');
  } catch (error) { $('#adjust-error').textContent = error.message; }
});

async function showHistory(product) {
  $('#history-title').textContent = `History · ${product.name}`;
  const list = $('#history-list'); list.innerHTML = '<p class="empty">Loading…</p>'; $('#history-dialog').showModal();
  try {
    const movements = await request(`/api/products/${product.id}/movements`);
    list.innerHTML = movements.length ? movements.map((m) => `<div class="history-row"><span class="history-change ${m.change > 0 ? 'plus' : 'minus'}">${m.change > 0 ? '+' : ''}${m.change} ${escapeHtml(product.unit)}</span><div><div class="history-reason">${escapeHtml(m.reason)}</div><div class="history-meta">${new Date(m.createdAtUtc).toLocaleString()}</div></div><span>→ ${m.quantityAfter}</span></div>`).join('') : '<p class="empty">No stock movements yet.</p>';
  } catch (error) { list.innerHTML = `<p class="empty">${escapeHtml(error.message)}</p>`; }
}

document.querySelectorAll('[data-close]').forEach((button) => button.addEventListener('click', () => button.closest('dialog').close()));
for (const dialog of document.querySelectorAll('dialog')) dialog.addEventListener('click', (event) => { if (event.target === dialog) dialog.close(); });
function debounce(fn, delay) { let timer; return (...args) => { clearTimeout(timer); timer = setTimeout(() => fn(...args), delay); }; }
loadProducts();
