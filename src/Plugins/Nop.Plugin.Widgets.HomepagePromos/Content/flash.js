/* Homepage promotions — flash deal countdowns. Each [data-ac-countdown] holds the
   seconds left as worked out by the server; the browser only counts down from it,
   so a wrong clock on the customer's device doesn't matter. When a timer marked
   data-ac-reload reaches zero the page reloads to show the deal's next state
   (teaser -> live, live -> gone). */
(function () {
  'use strict';

  function pad(n) { return (n < 10 ? '0' : '') + n; }

  function format(seconds) {
    var d = Math.floor(seconds / 86400);
    var h = Math.floor((seconds % 86400) / 3600);
    var m = Math.floor((seconds % 3600) / 60);
    var s = seconds % 60;
    return (d > 0 ? d + 'd ' : '') + pad(h) + ':' + pad(m) + ':' + pad(s);
  }

  function init() {
    var timers = Array.prototype.map.call(document.querySelectorAll('[data-ac-countdown]'), function (el) {
      var seconds = parseInt(el.getAttribute('data-ac-countdown'), 10) || 0;
      return {
        el: el,
        end: Date.now() + seconds * 1000,
        //never reload for a timer that was already at zero, or the page could reload forever
        reload: seconds > 0 && el.hasAttribute('data-ac-reload')
      };
    });
    if (!timers.length) return;

    var reloading = false;
    function tick() {
      var now = Date.now();
      timers.forEach(function (t) {
        var left = Math.max(0, Math.ceil((t.end - now) / 1000));
        t.el.textContent = format(left);
        if (left === 0 && t.reload && !reloading) {
          reloading = true;
          //a moment's grace so the server is past the boundary too
          setTimeout(function () { window.location.reload(); }, 1500);
        }
      });
    }

    tick();
    setInterval(tick, 1000);
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})();
