
(function () {
    'use strict';

    var hamburger = document.getElementById('clinicHeaderHamburger');
    var drawer = document.getElementById('clinicMobileDrawer');
    var overlay = document.getElementById('clinicDrawerOverlay');
    var closeBtn = document.getElementById('clinicDrawerClose');

    if (!hamburger || !drawer || !overlay) {
        return;
    }

    var OPEN_CLASS = 'clinic-drawer--open';
    var LOCK_CLASS = 'clinic-no-scroll';
    var FOCUSABLE = 'a[href], button:not([disabled]), [tabindex]:not([tabindex="-1"])';
    var desktopQuery = window.matchMedia('(min-width: 1280px)');

    function isOpen() {
        return drawer.classList.contains(OPEN_CLASS);
    }

    function openDrawer() {
        drawer.classList.add(OPEN_CLASS);
        overlay.classList.add(OPEN_CLASS);
        hamburger.setAttribute('aria-expanded', 'true');
        document.documentElement.classList.add(LOCK_CLASS);

        // Đợi 1 frame để drawer đã hiển thị rồi mới chuyển focus
        window.requestAnimationFrame(function () {
            if (closeBtn) {
                closeBtn.focus();
            }
        });
    }

    function closeDrawer(restoreFocus) {
        drawer.classList.remove(OPEN_CLASS);
        overlay.classList.remove(OPEN_CLASS);
        hamburger.setAttribute('aria-expanded', 'false');
        document.documentElement.classList.remove(LOCK_CLASS);

        if (restoreFocus) {
            hamburger.focus();
        }
    }

    hamburger.addEventListener('click', function () {
        if (isOpen()) {
            closeDrawer(true);
        } else {
            openDrawer();
        }
    });

    if (closeBtn) {
        closeBtn.addEventListener('click', function () {
            closeDrawer(true);
        });
    }

    overlay.addEventListener('click', function () {
        closeDrawer(true);
    });

    document.addEventListener('keydown', function (e) {
        if (!isOpen()) {
            return;
        }

        if (e.key === 'Escape') {
            e.preventDefault();
            closeDrawer(true);
            return;
        }

        if (e.key === 'Tab') {
            var items = drawer.querySelectorAll(FOCUSABLE);
            if (items.length === 0) {
                e.preventDefault();
                return;
            }

            var first = items[0];
            var last = items[items.length - 1];
            var active = document.activeElement;

            if (!drawer.contains(active)) {
                e.preventDefault();
                first.focus();
            } else if (e.shiftKey && active === first) {
                e.preventDefault();
                last.focus();
            } else if (!e.shiftKey && active === last) {
                e.preventDefault();
                first.focus();
            }
        }
    });

    function handleDesktopChange(e) {
        if (e.matches && isOpen()) {
            closeDrawer(false);
        }
    }

    if (desktopQuery.addEventListener) {
        desktopQuery.addEventListener('change', handleDesktopChange);
    } else if (desktopQuery.addListener) {
        desktopQuery.addListener(handleDesktopChange); // Safari cũ
    }

    // Quay lại bằng nút Back (bfcache) không để drawer ở trạng thái mở
    window.addEventListener('pageshow', function (e) {
        if (e.persisted && isOpen()) {
            closeDrawer(false);
        }
    });
})();
