/* Atlas Commerce — storefront skin helpers.
   1. Cart badge: AjaxCart writes "(3)" into .cart-qty; render it as a bare number badge.
   2. Cart total: mirror the flyout cart subtotal under the header cart icon.
   3. Prices: split "GH₵1,299.00" into symbol / whole / cents so cents render superscript. */
(function (window, document) {
    'use strict';

    function onReady(fn) {
        if (document.readyState !== 'loading') fn();
        else document.addEventListener('DOMContentLoaded', fn);
    }

    /* ---------- 1. cart / wishlist count badges ---------- */
    function normalizeCount(el) {
        var raw = (el.textContent || '').trim();
        var digits = raw.replace(/[^\d]/g, '');
        var n = digits === '' ? 0 : parseInt(digits, 10);
        var display = String(n);
        if (el.textContent !== display) el.textContent = display;
        el.setAttribute('data-count', display);
        el.classList.toggle('is-zero', n === 0);
    }

    function watchCount(selector) {
        var el = document.querySelector(selector);
        if (!el || !window.MutationObserver) return;
        normalizeCount(el);
        new MutationObserver(function () { normalizeCount(el); })
            .observe(el, { childList: true, characterData: true, subtree: true });
    }

    /* ---------- 2. cart total under the icon ---------- */
    function syncCartTotal() {
        var target = document.querySelector('[data-ac-cart-total]');
        if (!target) return;
        var src = document.querySelector('#flyout-cart .totals strong');
        var text = src ? (src.textContent || '').trim() : '';
        if (target.textContent !== text) target.textContent = text;
    }

    function watchFlyout() {
        var flyout = document.getElementById('flyout-cart');
        syncCartTotal();
        if (!flyout || !window.MutationObserver) return;
        new MutationObserver(syncCartTotal).observe(flyout, { childList: true, subtree: true });
    }

    /* ---------- 3. price formatting ---------- */
    // Matches: [prefix][digits with , . or space grouping][. or , + 2 decimals][suffix]
    var PRICE_RE = /^(\D*?)\s*(\d[\d.,\s  ]*?)([.,])(\d{2})\s*(\D*)$/;

    function formatPrice(el) {
        if (!el || el.getAttribute('data-ac-formatted') === '1') return;
        if (el.children.length) return; // already has markup, leave it alone
        var text = (el.textContent || '').trim();
        var m = PRICE_RE.exec(text);
        if (!m) return;
        var prefix = m[1], whole = m[2].trim(), cents = m[4], suffix = m[5];
        el.setAttribute('aria-label', text);
        el.innerHTML = '';
        function span(cls, value) {
            var s = document.createElement('span');
            s.className = cls;
            s.setAttribute('aria-hidden', 'true');
            s.textContent = value;
            el.appendChild(s);
        }
        if (prefix) span('ac-price__sym', prefix.trim());
        span('ac-price__whole', whole);
        span('ac-price__cents', cents);
        if (suffix) span('ac-price__suffix', ' ' + suffix.trim());
        el.setAttribute('data-ac-formatted', '1');
    }

    function formatAllPrices(root) {
        var scope = root || document;
        var nodes = scope.querySelectorAll(
            '.ac-tile [data-ac-price], ' +
            '.atlas-product-overview .product-price span[class*="price-value-"]'
        );
        for (var i = 0; i < nodes.length; i++) formatPrice(nodes[i]);
    }

    function watchPdpPrice() {
        // Attribute changes re-render the PDP price via AJAX — re-apply formatting.
        var box = document.querySelector('.atlas-product-overview .prices');
        if (!box || !window.MutationObserver) return;
        new MutationObserver(function (records) {
            for (var i = 0; i < records.length; i++) {
                var t = records[i].target;
                var el = t.nodeType === 3 ? t.parentNode : t;
                if (el && el.getAttribute && el.getAttribute('data-ac-formatted') === '1' && !el.querySelector('.ac-price__whole')) {
                    el.removeAttribute('data-ac-formatted');
                }
            }
            formatAllPrices(box);
        }).observe(box, { childList: true, characterData: true, subtree: true });
    }

    function watchCatalog() {
        // Category filters / paging replace the product grid via AJAX in nop 4.6+.
        var grid = document.querySelector('.products-wrapper, .product-grid, .product-list');
        if (!grid || !window.MutationObserver) return;
        new MutationObserver(function () { formatAllPrices(grid); })
            .observe(grid, { childList: true, subtree: true });
    }

    onReady(function () {
        watchCount('.header-links .cart-qty');
        watchFlyout();
        formatAllPrices();
        watchPdpPrice();
        watchCatalog();
    });
})(window, document);
