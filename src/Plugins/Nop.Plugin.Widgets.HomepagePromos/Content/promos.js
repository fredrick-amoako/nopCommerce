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

  function init() {
    document.querySelectorAll('[data-ac-scroller]').forEach(initScroller);
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})();
