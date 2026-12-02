/* Homepage promotions — horizontal scrollers for the home page promo hero and
   product shelves. The track scrolls natively (touch, trackpad, keyboard);
   the arrow buttons page it by one visible width and hide at either end. */
(function () {
  'use strict';

  function initScroller(root) {
    var track = root.querySelector('.ac-scroller__track');
    var prev = root.querySelector('[data-ac-scroll="-1"]');
    var next = root.querySelector('[data-ac-scroll="1"]');
    if (!track || !prev || !next) return;

    function update() {
      var max = track.scrollWidth - track.clientWidth;
      var rtl = getComputedStyle(track).direction === 'rtl';
      var pos = Math.abs(track.scrollLeft);
      var atStart = pos <= 2;
      var atEnd = pos >= max - 2;
      (rtl ? next : prev).hidden = atStart;
      (rtl ? prev : next).hidden = atEnd || max <= 2;
    }

    function page(direction) {
      var rtl = getComputedStyle(track).direction === 'rtl';
      track.scrollBy({ left: direction * (rtl ? -1 : 1) * track.clientWidth * 0.9, behavior: 'smooth' });
    }

    prev.addEventListener('click', function () { page(-1); });
    next.addEventListener('click', function () { page(1); });
    track.addEventListener('scroll', update, { passive: true });
    window.addEventListener('resize', update);
    // Pictures load after first paint and change the scroll width.
    track.querySelectorAll('img').forEach(function (img) {
      if (!img.complete) img.addEventListener('load', update, { once: true });
    });
    update();
  }

  // Main banner: looping arrows, dots, autoplay every 6s with a pause button. Autoplay pauses while
  // the pointer or keyboard focus is on the banner and never starts for visitors
  // who ask for reduced motion.
  function initBanner(root) {
    var track = root.querySelector('.ac-scroller__track');
    var prev = root.querySelector('[data-ac-scroll="-1"]');
    var next = root.querySelector('[data-ac-scroll="1"]');
    var dots = Array.prototype.slice.call(root.querySelectorAll('[data-ac-banner-dot]'));
    var toggle = root.querySelector('[data-ac-banner-toggle]');
    var count = dots.length;
    if (!track || count < 2) return;

    var reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var userPaused = reduceMotion;
    var hovering = false;
    var timer = null;

    function current() {
      return Math.round(Math.abs(track.scrollLeft) / Math.max(track.clientWidth, 1));
    }

    function go(index) {
      var rtl = getComputedStyle(track).direction === 'rtl';
      track.scrollTo({ left: (rtl ? -1 : 1) * index * track.clientWidth, behavior: reduceMotion ? 'auto' : 'smooth' });
    }

    function sync() {
      var index = current();
      dots.forEach(function (dot, i) {
        if (i === index) dot.setAttribute('aria-current', 'true');
        else dot.removeAttribute('aria-current');
      });
    }

    function schedule() {
      clearInterval(timer);
      timer = null;
      root.classList.toggle('is-paused', userPaused);
      if (toggle) toggle.setAttribute('aria-label', toggle.getAttribute(userPaused ? 'data-label-play' : 'data-label-pause'));
      if (userPaused || hovering) return;
      timer = setInterval(function () { go((current() + 1) % count); }, 6000);
    }

    dots.forEach(function (dot, i) {
      dot.addEventListener('click', function () { go(i); });
    });
    // Unlike the shelves, the banner loops, so its arrows never hide.
    [prev, next].forEach(function (btn, i) {
      if (!btn) return;
      btn.hidden = false;
      btn.addEventListener('click', function () { go((current() + (i ? 1 : -1) + count) % count); });
    });
    if (toggle) toggle.addEventListener('click', function () { userPaused = !userPaused; schedule(); });

    root.addEventListener('mouseenter', function () { hovering = true; schedule(); });
    root.addEventListener('mouseleave', function () { hovering = false; schedule(); });
    root.addEventListener('focusin', function () { hovering = true; schedule(); });
    root.addEventListener('focusout', function (e) {
      if (!root.contains(e.relatedTarget)) { hovering = false; schedule(); }
    });
    track.addEventListener('scroll', sync, { passive: true });

    sync();
    schedule();
  }

  function init() {
    document.querySelectorAll('[data-ac-scroller]').forEach(initScroller);
    document.querySelectorAll('[data-ac-banner]').forEach(initBanner);
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})();
