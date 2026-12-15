(() => {
    // Mobile nav toggle
    const navToggle = document.getElementById('mobile-nav-toggle');
    const mobileDrawer = document.getElementById('mobile-drawer');
    const searchToggle = document.getElementById('header-search-toggle');
    const searchDrawer = document.getElementById('header-search-drawer');
    const searchInput = document.getElementById('header-search-input');
    const searchClose = document.getElementById('header-search-close');

    function closeSearchDrawer() {
        if (!searchDrawer || searchDrawer.hasAttribute('hidden')) return;
        searchDrawer.setAttribute('hidden', '');
        if (searchToggle) searchToggle.setAttribute('aria-expanded', 'false');
    }

    if (searchToggle && searchDrawer) {
        searchToggle.addEventListener('click', () => {
            const isHidden = searchDrawer.hasAttribute('hidden');
            if (isHidden) {
                if (mobileDrawer && !mobileDrawer.hasAttribute('hidden')) {
                    mobileDrawer.setAttribute('hidden', '');
                    if (navToggle) navToggle.setAttribute('aria-expanded', 'false');
                }
                searchDrawer.removeAttribute('hidden');
                searchToggle.setAttribute('aria-expanded', 'true');
                if (searchInput) setTimeout(() => searchInput.focus(), 40);
            } else {
                closeSearchDrawer();
            }
        });
    }

    if (searchClose) {
        searchClose.addEventListener('click', closeSearchDrawer);
    }

    if (navToggle && mobileDrawer) {
        navToggle.addEventListener('click', () => {
            const isHidden = mobileDrawer.hasAttribute('hidden');
            if (isHidden) {
                closeSearchDrawer();
                mobileDrawer.removeAttribute('hidden');
                navToggle.setAttribute('aria-expanded', 'true');
            } else {
                mobileDrawer.setAttribute('hidden', '');
                navToggle.setAttribute('aria-expanded', 'false');
            }
        });
    }

    // Mobile filters toggle
    const filterBtn = document.getElementById('open-filters-btn');
    const filtersAside = document.getElementById('shop-filters');
    if (filterBtn && filtersAside) {
        filterBtn.addEventListener('click', () => {
            filtersAside.classList.toggle('is-open');
        });
    }

    // Toast helper
    let toastTimer = null;
    function showToast(text) {
        const toast = document.getElementById('bs-toast');
        const textEl = document.getElementById('bs-toast-text');
        if (!toast || !textEl) return;
        textEl.textContent = text;
        toast.removeAttribute('hidden');
        clearTimeout(toastTimer);
        toastTimer = setTimeout(() => toast.setAttribute('hidden', ''), 3600);
    }

    // AJAX quick add-to-cart on product cards
    document.querySelectorAll('.js-quick-add-form').forEach(form => {
        form.addEventListener('submit', async (e) => {
            e.preventDefault();
            const btn = form.querySelector('button[type="submit"]');
            if (btn) btn.disabled = true;

            try {
                const res = await fetch(form.action, {
                    method: 'POST',
                    body: new FormData(form),
                    headers: { 'X-Requested-With': 'XMLHttpRequest' }
                });
                const data = await res.json();
                if (data && data.success) {
                    const badge = document.getElementById('header-cart-count');
                    if (badge) badge.textContent = data.count;
                    showToast(data.message || 'Ürün sepete eklendi.');
                } else {
                    showToast((data && data.message) || 'Ürün eklenemedi.');
                }
            } catch {
                form.submit();
            } finally {
                if (btn) btn.disabled = false;
            }
        });
    });

    // Animated Order Cancellation Modal
    const cancelModal = document.getElementById('bs-cancel-modal');
    const cancelOrderNum = document.getElementById('bs-cancel-order-number');
    const cancelConfirmBtn = document.getElementById('bs-cancel-modal-confirm');
    const cancelDismissBtn = document.getElementById('bs-cancel-modal-dismiss');
    const cancelCloseBtn = document.getElementById('bs-cancel-modal-close');
    let pendingCancelForm = null;

    function openCancelModal(form) {
        if (!cancelModal) return;
        pendingCancelForm = form;
        if (cancelOrderNum) {
            cancelOrderNum.textContent = form.dataset.orderNumber || 'Sipariş';
        }
        cancelModal.removeAttribute('hidden');
        document.body.style.overflow = 'hidden';
        requestAnimationFrame(() => {
            requestAnimationFrame(() => {
                cancelModal.classList.add('is-open');
                if (cancelDismissBtn) cancelDismissBtn.focus();
            });
        });
    }

    function closeCancelModal() {
        if (!cancelModal || cancelModal.hasAttribute('hidden')) return;
        cancelModal.classList.remove('is-open');
        document.body.style.overflow = '';
        setTimeout(() => {
            cancelModal.setAttribute('hidden', '');
            pendingCancelForm = null;
        }, 260);
    }

    document.querySelectorAll('.js-cancel-order-form').forEach(form => {
        form.addEventListener('submit', (e) => {
            if (form.dataset.confirmed === 'true') return;
            e.preventDefault();
            openCancelModal(form);
        });
    });

    if (cancelConfirmBtn) {
        cancelConfirmBtn.addEventListener('click', () => {
            if (!pendingCancelForm) return;
            pendingCancelForm.dataset.confirmed = 'true';
            cancelConfirmBtn.disabled = true;
            cancelConfirmBtn.textContent = 'İptal Ediliyor...';
            pendingCancelForm.submit();
        });
    }

    if (cancelDismissBtn) cancelDismissBtn.addEventListener('click', closeCancelModal);
    if (cancelCloseBtn) cancelCloseBtn.addEventListener('click', closeCancelModal);

    if (cancelModal) {
        cancelModal.addEventListener('click', (e) => {
            if (e.target === cancelModal) closeCancelModal();
        });
    }

    document.addEventListener('keydown', (e) => {
        if (e.key === 'Escape') {
            closeCancelModal();
            closeSearchDrawer();
        }
    });

    document.addEventListener('click', (e) => {
        if (!searchDrawer || searchDrawer.hasAttribute('hidden')) return;
        const header = document.getElementById('site-header');
        if (header && !header.contains(e.target)) {
            closeSearchDrawer();
        }
    });

    // AJAX Wishlist Heart Toggle
    document.querySelectorAll('.js-fav-form').forEach(form => {
        form.addEventListener('submit', async (e) => {
            e.preventDefault();
            const btn = form.querySelector('.bs-fav-btn');
            const svg = btn ? btn.querySelector('svg') : null;
            try {
                const res = await fetch(form.action, {
                    method: 'POST',
                    body: new FormData(form),
                    headers: { 'X-Requested-With': 'XMLHttpRequest' }
                });
                const data = await res.json();
                if (data && data.success) {
                    if (btn) btn.classList.toggle('is-wished', data.added);
                    if (svg) svg.setAttribute('fill', data.added ? 'currentColor' : 'none');
                    const badge = document.getElementById('header-wish-count');
                    if (badge) badge.textContent = data.count;
                    showToast(data.message);
                }
            } catch {
                form.submit();
            }
        });
    });
})();
