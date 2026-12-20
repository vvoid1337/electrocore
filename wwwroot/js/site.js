
function getCsrfToken() {
    const meta = document.querySelector('meta[name="csrf-token"]');
    return meta ? meta.getAttribute('content') : '';
}

// Берем AntiForgery-токен из meta-тега и кидаем его в заголовок при каждом POST-запросе
function secureFetch(url, options = {}) {
    options.headers = options.headers || {};
    if (options.method && options.method.toUpperCase() === 'POST') {
        const token = getCsrfToken();
        if (token) {
            options.headers['RequestVerificationToken'] = token;
        }
    }
    return fetch(url, options);
}

function showToast(message, type = 'success') {
    const container = document.getElementById('toastContainer');
    if (!container) return;

    let icon = 'fa-check';
    let borderClass = 'border-success';
    if (type === 'danger') {
        icon = 'fa-circle-exclamation';
        borderClass = 'border-danger';
    } else if (type === 'info') {
        icon = 'fa-info';
        borderClass = 'border-primary';
    }

    const toastEl = document.createElement('div');
    toastEl.className = `toast align-items-center bg-white text-dark shadow-lg border ${borderClass} mb-2`;
    toastEl.style.borderRadius = 'var(--radius-md)';
    toastEl.style.minWidth = '280px';
    toastEl.setAttribute('role', 'alert');
    toastEl.setAttribute('aria-live', 'assertive');
    toastEl.setAttribute('aria-atomic', 'true');
    toastEl.innerHTML = `
        <div class="d-flex align-items-center p-2">
            <div class="toast-body d-flex align-items-center gap-2 py-1">
                <span class="rounded-circle d-flex align-items-center justify-content-center ${type === 'danger' ? 'bg-danger text-white' : (type === 'info' ? 'bg-primary text-white' : 'bg-success text-white')}" style="width: 26px; height: 26px; font-size: 0.75rem; flex-shrink: 0;">
                    <i class="fas ${icon}"></i>
                </span>
                <span class="small fw-semibold text-slate-800 toast-message-text"></span>
            </div>
            <button type="button" class="btn-close me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>
        </div>
    `;
    toastEl.querySelector('.toast-message-text').textContent = message;

    container.appendChild(toastEl);
    const bsToast = new bootstrap.Toast(toastEl, { delay: 3500 });
    bsToast.show();
    toastEl.addEventListener('hidden.bs.toast', () => toastEl.remove());
}

// Добавление в корзину через fetch и сразу обновление счетчика/суммы в шапке
function addToCartAjax(productId, quantity = 1) {
    const formData = new FormData();
    formData.append('id', productId);
    formData.append('quantity', quantity);

    secureFetch('/Cart/Add', {
        method: 'POST',
        body: formData
    })
    .then(r => r.json())
    .then(data => {
        if (data.success) {
            updateCartHeader(data.count, data.total);
            showToast(data.message || 'Товар добавлен в корзину!', 'success');
        } else {
            showToast(data.message || 'Не удалось добавить товар', 'danger');
        }
    })
    .catch(err => {
        console.error(err);
        showToast('Произошла ошибка при обращении к серверу', 'danger');
    });
}

function updateCartHeader(count, total) {
    const badges = document.querySelectorAll('.cart-count-badge');
    badges.forEach(b => {
        b.textContent = count;
        b.style.display = count > 0 ? 'flex' : 'none';
    });

    const sumEls = document.querySelectorAll('.cart-total-badge');
    const formatted = new Intl.NumberFormat('ru-RU').format(total);
    sumEls.forEach(s => {
        s.textContent = `${formatted} ₽`;
    });
}

function toggleFavoriteAjax(btn, productId) {
    const formData = new FormData();
    formData.append('id', productId);

    return secureFetch('/Catalog/ToggleFavorite', {
        method: 'POST',
        body: formData
    })
    .then(r => r.json())
    .then(data => {
        if (data.success) {

            const btns = document.querySelectorAll(`[data-favorite-id="${productId}"]`);
            const targetBtns = btns.length > 0 ? Array.from(btns) : [btn];

            targetBtns.forEach(b => {
                const icon = b.querySelector('i');
                const label = b.querySelector('.favorite-btn-label');
                if (data.isFavorite) {
                    b.classList.add('active-favorite');
                    b.setAttribute('title', 'Удалить из избранного');
                    if (icon) {
                        icon.classList.remove('far');
                        icon.classList.add('fas');
                    }
                    if (label) label.textContent = 'В избранном';
                } else {
                    b.classList.remove('active-favorite');
                    b.setAttribute('title', 'Добавить в избранное');
                    if (icon) {
                        icon.classList.remove('fas');
                        icon.classList.add('far');
                    }
                    if (label) label.textContent = 'В избранное';
                }
            });

            if (data.isFavorite) {
                showToast('Товар добавлен в избранное', 'success');
            } else {
                showToast('Товар удален из избранного', 'info');
            }

            const favBadges = document.querySelectorAll('.favorites-count-badge');
            favBadges.forEach(b => {
                b.textContent = data.count;
                b.style.display = data.count > 0 ? 'flex' : 'none';
            });
        }
    })
    .catch(err => console.error(err));
}

function toggleCompareAjax(btn, productId) {
    const formData = new FormData();
    formData.append('id', productId);

    return secureFetch('/Catalog/ToggleComparison', {
        method: 'POST',
        body: formData
    })
    .then(r => r.json())
    .then(data => {
        if (data.success) {

            const btns = document.querySelectorAll(`[data-compare-id="${productId}"]`);
            const targetBtns = btns.length > 0 ? Array.from(btns) : [btn];

            targetBtns.forEach(b => {
                const label = b.querySelector('.compare-btn-label, .compare-label');
                if (data.inComparison) {
                    b.classList.add('active-compare');
                    b.setAttribute('title', 'Удалить из сравнения');
                    if (label) label.textContent = 'В сравнении';
                } else {
                    b.classList.remove('active-compare');
                    b.setAttribute('title', 'Добавить к сравнению');
                    if (label) label.textContent = 'Сравнить';
                }
            });

            if (data.inComparison) {
                const typeLabel = data.productType ? `«${data.productType}» (${data.groupCount}/4)` : '';
                if (data.groupsCount > 1) {
                    showToast(`Добавлено в группу сравнения ${typeLabel}. Разные типы сравниваются раздельно`, 'success');
                } else {
                    showToast(`Товар добавлен в сравнение ${typeLabel}`, 'success');
                }
            } else {
                showToast('Товар удален из сравнения', 'info');
            }

            const compBadges = document.querySelectorAll('.compare-count-badge');
            compBadges.forEach(b => {
                b.textContent = data.count;
                b.style.display = data.count > 0 ? 'flex' : 'none';
            });
        }
        return data;
    })
    .catch(err => console.error(err));
}

function addToWaitlistAjax(productId) {
    const modalEl = document.getElementById('waitlistModal');
    const idInput = document.getElementById('waitlistProductId');
    const emailInput = document.getElementById('waitlistEmailInput');

    if (!modalEl || !idInput || !emailInput) return;

    idInput.value = productId;
    const userEmailMeta = document.querySelector('meta[name="current-user-email"]');
    if (userEmailMeta && userEmailMeta.content) {
        emailInput.value = userEmailMeta.content;
    } else if (!emailInput.value) {
        emailInput.value = '';
    }

    const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
    modal.show();
    setTimeout(() => emailInput.focus(), 250);
}

function submitWaitlistForm(e) {
    e.preventDefault();
    const productId = document.getElementById('waitlistProductId').value;
    const email = document.getElementById('waitlistEmailInput').value.trim();
    if (!email) return;

    const formData = new FormData();
    formData.append('id', productId);
    formData.append('email', email);

    secureFetch('/Catalog/AddToWaitlist', {
        method: 'POST',
        body: formData
    })
    .then(r => r.json())
    .then(data => {
        const modalEl = document.getElementById('waitlistModal');
        const modal = bootstrap.Modal.getInstance(modalEl);
        if (modal) modal.hide();

        if (data.success) {
            showToast(data.message, data.added ? 'success' : 'info');
        } else {
            showToast(data.message || 'Не удалось добавить в лист ожидания', 'danger');
        }
    })
    .catch(err => console.error(err));
}

let pendingConfirmAction = null;
function confirmAction(title, message, onConfirm) {
    const modalEl = document.getElementById('confirmActionModal');
    if (!modalEl) {
        onConfirm();
        return;
    }
    document.getElementById('confirmModalTitle').textContent = title || 'Подтвердите действие';
    document.getElementById('confirmModalMessage').textContent = message || 'Вы уверены?';
    pendingConfirmAction = onConfirm;
    bootstrap.Modal.getOrCreateInstance(modalEl).show();
}

function confirmFormSubmit(event, form, title, message) {
    if (form.dataset.confirmed === 'true') {
        form.dataset.confirmed = 'false';
        return true;
    }
    event.preventDefault();
    confirmAction(title, message, () => {
        form.dataset.confirmed = 'true';
        form.submit();
    });
    return false;
}

function updateCartQuantityAjax(productId, newQty) {
    if (newQty < 1) return;

    const formData = new FormData();
    formData.append('id', productId);
    formData.append('quantity', newQty);

    secureFetch('/Cart/Update', {
        method: 'POST',
        body: formData
    })
    .then(r => r.json())
    .then(data => {
        if (data.success) {
            updateCartHeader(data.count, data.total);

            if (data.stockLimited) {
                showToast(`На складе доступно только ${data.itemQuantity} шт.`, 'info');
            }

            const formattedItemTotal = new Intl.NumberFormat('ru-RU').format(data.itemTotal) + ' ₽';
            const rowTotal = document.getElementById(`item-total-${productId}`);
            if (rowTotal) rowTotal.textContent = formattedItemTotal;
            const mobileTotal = document.getElementById(`item-total-m-${productId}`);
            if (mobileTotal) mobileTotal.textContent = formattedItemTotal;

            const qtyInput = document.getElementById(`qty-input-${productId}`);
            if (qtyInput) qtyInput.value = data.itemQuantity;
            const qtyInputM = document.getElementById(`qty-input-m-${productId}`);
            if (qtyInputM) qtyInputM.value = data.itemQuantity;

            const pageCount = document.getElementById('cart-page-count');
            if (pageCount) {
                pageCount.textContent = `${data.count} шт.`;
            }
            const pageTotal = document.getElementById('cart-page-total');
            if (pageTotal) {
                pageTotal.textContent = new Intl.NumberFormat('ru-RU').format(data.total) + ' ₽';
            }
            document.dispatchEvent(new CustomEvent('cart:updated', { detail: data }));
        }
    })
    .catch(err => console.error(err));
}

function removeCartItemAjax(productId) {
    const formData = new FormData();
    formData.append('id', productId);

    secureFetch('/Cart/Remove', {
        method: 'POST',
        body: formData
    })
    .then(r => r.json())
    .then(data => {
        if (data.success) {
            updateCartHeader(data.count, data.total);
            const row = document.getElementById(`cart-row-${productId}`);
            if (row) row.remove();
            const cardMobile = document.getElementById(`cart-card-mobile-${productId}`);
            if (cardMobile) cardMobile.remove();

            const pageCount = document.getElementById('cart-page-count');
            if (pageCount) {
                pageCount.textContent = `${data.count} шт.`;
            }
            const pageTotal = document.getElementById('cart-page-total');
            if (pageTotal) {
                pageTotal.textContent = new Intl.NumberFormat('ru-RU').format(data.total) + ' ₽';
            }

            if (data.count === 0) {
                location.reload();
            }

            document.dispatchEvent(new CustomEvent('cart:updated', { detail: data }));
            showToast(data.message, 'info');
        }
    })
    .catch(err => console.error(err));
}

function markNotificationReadAjax(btn, notifId) {
    const formData = new FormData();
    formData.append('id', notifId);

    secureFetch('/Notifications/MarkAsRead', {
        method: 'POST',
        body: formData
    })
    .then(r => r.json())
    .then(data => {
        if (data.success) {
            const card = document.getElementById(`notif-card-${notifId}`);
            if (card) {
                card.classList.remove('bg-light');
                card.classList.add('opacity-75');
            }
            if (btn) btn.remove();

            const badge = document.querySelector('.notif-count-badge');
            if (badge) {
                badge.textContent = data.unreadCount;
                badge.style.display = data.unreadCount > 0 ? 'flex' : 'none';
            }
            showToast('Уведомление отмечено как прочитанное', 'success');
        }
    })
    .catch(err => console.error(err));
}

function formatRub(amount) {
    return new Intl.NumberFormat('ru-RU').format(Math.round(amount)) + ' ₽';
}

function escapeHtml(text) {
    const div = document.createElement('div');
    div.textContent = text ?? '';
    return div.innerHTML;
}

function openMiniCartDrawer() {
    const el = document.getElementById('miniCartOffcanvas');
    if (!el) {
        window.location.href = '/Cart';
        return;
    }
    bootstrap.Offcanvas.getOrCreateInstance(el).show();
    loadMiniCartDrawer();
}

function loadMiniCartDrawer() {
    const body = document.getElementById('miniCartBody');
    const footer = document.getElementById('miniCartFooter');
    const banner = document.getElementById('miniCartShippingBanner');
    const subtitle = document.getElementById('miniCartSubtitle');
    if (!body) return;

    fetch('/Cart/MiniCart')
        .then(r => r.json())
        .then(data => {
            updateCartHeader(data.count, data.total);

            if (!data.items || data.items.length === 0) {
                if (subtitle) subtitle.textContent = 'Корзина пока пуста';
                if (banner) banner.style.display = 'none';
                if (footer) footer.style.display = 'none';
                body.innerHTML = `
                    <div class="text-center my-auto py-4">
                        <div class="rounded-circle bg-light border d-inline-flex align-items-center justify-content-center mb-3" style="width: 64px; height: 64px;">
                            <i class="fas fa-bag-shopping fs-4 text-muted"></i>
                        </div>
                        <h6 class="fw-bold mb-1">Ваша корзина пуста</h6>
                        <p class="small text-muted mb-3">Добавьте устройства из каталога для оформления заказа</p>
                        <a href="/Catalog" class="btn btn-primary btn-sm btn-store-action px-4">Перейти в каталог</a>
                    </div>
                `;
                return;
            }

            if (subtitle) subtitle.textContent = `Выбрано устройств: ${data.count} шт.`;

            if (banner) {
                banner.style.display = 'block';
                const threshold = data.freeShippingThreshold || 5000;
                const pct = Math.min(100, Math.round((data.total / threshold) * 100));
                const bar = document.getElementById('miniCartShippingBar');
                const txt = document.getElementById('miniCartShippingText');
                const pctEl = document.getElementById('miniCartShippingPercent');

                if (bar) {
                    bar.style.width = pct + '%';
                    bar.className = 'progress-bar ' + (pct >= 100 ? 'bg-success' : 'bg-primary');
                }
                if (pctEl) pctEl.textContent = pct + '%';
                if (txt) {
                    txt.innerHTML = data.amountToFreeShipping > 0
                        ? `До бесплатной доставки: <strong>${formatRub(data.amountToFreeShipping)}</strong>`
                        : `<span class="text-success"><i class="fas fa-truck-fast me-1"></i>Бесплатная доставка открыта!</span>`;
                }
            }

            let html = '<div class="d-flex flex-column gap-2">';
            data.items.forEach(item => {
                html += `
                    <div class="p-2 border rounded-3 bg-light d-flex align-items-center gap-2">
                        <img src="${escapeHtml(item.productImage)}" alt="" class="rounded bg-white border p-1 flex-shrink-0" style="width: 50px; height: 50px; object-fit: contain;" />
                        <div class="flex-grow-1 min-w-0">
                            <a href="/Catalog/Details/${item.productId}" class="fw-semibold small text-dark text-decoration-none d-block text-truncate">${escapeHtml(item.productName)}</a>
                            <div class="text-muted" style="font-size: 0.72rem;">${formatRub(item.unitPrice)} × ${item.quantity}</div>
                            <div class="d-flex align-items-center gap-1 mt-1">
                                <button type="button" class="btn btn-outline-secondary btn-sm py-0 px-2" onclick="miniCartUpdateQty(${item.productId}, ${item.quantity - 1})">-</button>
                                <span class="small fw-bold px-1">${item.quantity}</span>
                                <button type="button" class="btn btn-outline-secondary btn-sm py-0 px-2" onclick="miniCartUpdateQty(${item.productId}, ${item.quantity + 1})">+</button>
                            </div>
                        </div>
                        <div class="text-end flex-shrink-0">
                            <div class="fw-bold small text-primary">${formatRub(item.totalPrice)}</div>
                            <button type="button" class="btn btn-link btn-sm text-danger p-0 mt-1 text-decoration-none" onclick="miniCartRemoveItem(${item.productId})" title="Удалить">
                                <i class="fas fa-trash-can small"></i>
                            </button>
                        </div>
                    </div>
                `;
            });
            html += '</div>';
            body.innerHTML = html;

            if (footer) {
                footer.style.display = 'block';
                const delivEl = document.getElementById('miniCartDeliveryLabel');
                const sumEl = document.getElementById('miniCartTotalSum');
                if (delivEl) {
                    delivEl.innerHTML = data.shippingCost === 0
                        ? '<span class="text-success">Бесплатно</span>'
                        : formatRub(data.shippingCost);
                }
                if (sumEl) sumEl.textContent = formatRub(data.total + data.shippingCost);
            }
        })
        .catch(() => {
            body.innerHTML = '<div class="text-center text-danger small py-4">Ошибка загрузки корзины</div>';
        });
}

function miniCartUpdateQty(productId, qty) {
    if (qty <= 0) {
        miniCartRemoveItem(productId);
        return;
    }
    if (document.getElementById('cart-page-total')) {
        updateCartQuantityAjax(productId, qty);
        setTimeout(loadMiniCartDrawer, 150);
        return;
    }
    const fd = new FormData();
    fd.append('id', productId);
    fd.append('quantity', qty);
    secureFetch('/Cart/Update', { method: 'POST', body: fd })
        .then(r => r.json())
        .then(data => {
            if (data.stockLimited) showToast(`На складе доступно только ${data.itemQuantity} шт.`, 'info');
            loadMiniCartDrawer();
        });
}

function miniCartRemoveItem(productId) {
    if (document.getElementById('cart-page-total')) {
        removeCartItemAjax(productId);
        setTimeout(loadMiniCartDrawer, 150);
        return;
    }
    const fd = new FormData();
    fd.append('id', productId);
    secureFetch('/Cart/Remove', { method: 'POST', body: fd })
        .then(() => loadMiniCartDrawer());
}

// Живой поиск в шапке с небольшой задержкой, чтобы не спамить сервер на каждую букву
function initLiveSearch() {
    const input = document.getElementById('desktopSearchInput');
    const dropdown = document.getElementById('desktopLiveSearch');
    if (!input || !dropdown) return;

    let debounceTimer = null;

    input.addEventListener('input', () => {
        clearTimeout(debounceTimer);
        const q = input.value.trim();
        if (q.length < 2) {
            dropdown.classList.add('d-none');
            dropdown.innerHTML = '';
            return;
        }

        debounceTimer = setTimeout(() => {
            fetch(`/Catalog/QuickSearch?q=${encodeURIComponent(q)}`)
                .then(r => r.json())
                .then(items => {
                    if (!items || items.length === 0) {
                        dropdown.innerHTML = '<div class="p-3 text-center small text-muted">Ничего не найдено по вашему запросу</div>';
                        dropdown.classList.remove('d-none');
                        return;
                    }

                    let html = '';
                    items.forEach(p => {
                        const badge = p.hasLowStockDiscount
                            ? '<span class="badge bg-danger ms-1" style="font-size:0.65rem;">-30%</span>'
                            : (p.isOutOfStock ? '<span class="badge bg-secondary ms-1" style="font-size:0.65rem;">Под заказ</span>' : '');
                        html += `
                            <a href="/Catalog/Details/${p.id}" class="live-search-item">
                                <img src="${escapeHtml(p.imageUrl)}" class="live-search-thumb" alt="" />
                                <div class="flex-grow-1 min-w-0">
                                    <div class="fw-semibold small text-truncate">${escapeHtml(p.name)} ${badge}</div>
                                    <div class="text-muted" style="font-size: 0.72rem;">${escapeHtml(p.category)}</div>
                                </div>
                                <div class="fw-bold small text-nowrap ${p.hasLowStockDiscount ? 'text-danger' : 'text-dark'}">
                                    ${formatRub(p.effectivePrice)}
                                </div>
                            </a>
                        `;
                    });
                    html += `<a href="/Catalog/Index?search=${encodeURIComponent(q)}" class="d-block text-center py-2 small fw-semibold text-primary bg-light text-decoration-none">Показать все результаты →</a>`;
                    dropdown.innerHTML = html;
                    dropdown.classList.remove('d-none');
                })
                .catch(() => {});
        }, 220);
    });

    document.addEventListener('click', (e) => {
        if (!input.contains(e.target) && !dropdown.contains(e.target)) {
            dropdown.classList.add('d-none');
        }
    });
}

// Недавно просмотренные товары храним локально в браузере (до 6 штук)
const RECENT_VIEWED_KEY = 'electrocore_recently_viewed';

function recordRecentlyViewed(productId) {
    try {
        const list = JSON.parse(localStorage.getItem(RECENT_VIEWED_KEY) || '[]').filter(id => id !== productId);
        list.unshift(productId);
        localStorage.setItem(RECENT_VIEWED_KEY, JSON.stringify(list.slice(0, 6)));
    } catch { }
}

function renderRecentlyViewed(containerId, excludeId = null) {
    const container = document.getElementById(containerId);
    if (!container) return;

    let ids = [];
    try {
        ids = JSON.parse(localStorage.getItem(RECENT_VIEWED_KEY) || '[]')
            .filter(id => id !== excludeId)
            .slice(0, 4);
    } catch { }

    if (ids.length === 0) return;

    fetch(`/Catalog/GetByIds?ids=${ids.join(',')}`)
        .then(r => r.json())
        .then(products => {
            if (!products || products.length === 0) return;

            let cardsHtml = '';
            products.forEach(p => {
                cardsHtml += `
                    <div class="col">
                        <a href="/Catalog/Details/${p.id}" class="card border rounded-3 h-100 text-decoration-none bg-white p-2 shadow-sm overflow-hidden">
                            <div class="d-flex align-items-center gap-2" style="min-width: 0;">
                                <img src="${escapeHtml(p.imageUrl)}" alt="" class="rounded bg-light p-1 flex-shrink-0" style="width: 56px; height: 56px; object-fit: contain;" />
                                <div class="flex-grow-1 min-w-0" style="min-width: 0;">
                                    <div class="small fw-semibold text-dark text-truncate">${escapeHtml(p.name)}</div>
                                    <div class="small fw-bold ${p.hasLowStockDiscount ? 'text-danger' : 'text-primary'}">${formatRub(p.effectivePrice)}</div>
                                </div>
                            </div>
                        </a>
                    </div>
                `;
            });

            container.innerHTML = `
                <div class="mt-4 pt-2">
                    <h5 class="fw-bold mb-3"><i class="fas fa-clock-rotate-left text-primary me-2"></i>Вы недавно смотрели</h5>
                    <div class="row row-cols-1 row-cols-sm-2 row-cols-lg-4 g-2 g-md-3">
                        ${cardsHtml}
                    </div>
                </div>
            `;
        })
        .catch(() => {});
}

function incrementNotificationBadge() {
    document.querySelectorAll('.notif-count-badge').forEach(b => {
        const cur = parseInt(b.textContent || '0', 10) || 0;
        b.textContent = cur + 1;
        b.style.display = 'flex';
    });
}

// Глобальный SignalR для пушей о смене статуса заказа, поступлении товара и новых заказах
(function initGlobalSignalR() {
    if (typeof signalR === 'undefined') return;

    const conn = new signalR.HubConnectionBuilder()
        .withUrl('/chatHub')
        .withAutomaticReconnect()
        .build();

    window.storeSignalRConnection = conn;

    conn.on('OrderStatusUpdated', function (data) {
        if (!data) return;
        const currentUid = document.querySelector('meta[name="current-user-id"]')?.content || '';
        const isRecipient = !data.userId || data.userId === currentUid;

        if (isRecipient) {
            showToast(`Заказ ${data.orderNumber}: статус изменён на «${data.newStatus}»`, 'info');
            incrementNotificationBadge();
        }

        const liveBadge = document.getElementById('liveOrderStatusBadge');
        if (liveBadge && liveBadge.dataset.orderId === data.orderId) {
            liveBadge.innerHTML = `<i class="fas fa-truck me-1"></i> Статус: ${escapeHtml(data.newStatus)}`;
        }
    });

    conn.on('WaitlistRestocked', function (data) {
        if (!data) return;
        showToast(`Товар «${data.productName}» снова в наличии (${data.stock} шт.)!`, 'success');
        incrementNotificationBadge();
    });

    conn.on('NewOrderCreated', function (data) {
        const isStaff = document.querySelector('meta[name="is-staff"]')?.content === 'true';
        if (isStaff && data) {
            showToast(`Новый заказ ${data.orderNumber} от ${data.customerName} (${formatRub(data.totalAmount)})`, 'info');
        }
    });

    window.storeSignalRReady = conn.start()
        .then(() => true)
        .catch(() => false);

    window.addEventListener('pagehide', () => {
        if (conn.state !== signalR.HubConnectionState.Disconnected) {
            conn.stop().catch(() => {});
        }
    });
})();

document.addEventListener('DOMContentLoaded', () => {
    const waitlistForm = document.getElementById('waitlistModalForm');
    if (waitlistForm) {
        waitlistForm.addEventListener('submit', submitWaitlistForm);
    }

    const confirmBtn = document.getElementById('confirmModalOkBtn');
    if (confirmBtn) {
        confirmBtn.addEventListener('click', () => {
            const modalEl = document.getElementById('confirmActionModal');
            const modal = bootstrap.Modal.getInstance(modalEl);
            if (modal) modal.hide();
            if (typeof pendingConfirmAction === 'function') {
                const fn = pendingConfirmAction;
                pendingConfirmAction = null;
                fn();
            }
        });
    }

    initLiveSearch();
});
