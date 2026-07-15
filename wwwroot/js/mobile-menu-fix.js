(function () {
    function ready(fn) {
        if (document.readyState !== 'loading') fn();
        else document.addEventListener('DOMContentLoaded', fn);
    }

    ready(function () {
        const menu = document.getElementById('mobileFullMenu');
        const backdrop = document.getElementById('mobileMenuBackdrop');
        const bottomNav = document.getElementById('mobileBottomNav');
        const openBtn = document.getElementById('mobileMenuOpenBtn');
        const closeBtn = document.getElementById('mobileMenuCloseBtn');

        if (!menu || !backdrop || !openBtn) return;

        function hardClose() {
            menu.classList.remove('open', 'show', 'showing', 'hiding');
            backdrop.classList.remove('show');
            document.body.classList.remove('mobile-menu-open', 'offcanvas-open', 'modal-open');
            document.documentElement.classList.remove('mobile-menu-open');
            menu.setAttribute('aria-hidden', 'true');
            openBtn.setAttribute('aria-expanded', 'false');
            menu.style.transform = '';
            menu.style.visibility = '';
            menu.style.right = '';
            document.body.style.overflow = '';
            document.body.style.paddingRight = '';
            if (bottomNav) bottomNav.classList.remove('nav-hidden-by-menu');
            document.querySelectorAll('.offcanvas-backdrop').forEach(function (x) { x.remove(); });
        }

        function openMenu(e) {
            if (e) e.preventDefault();
            menu.classList.add('open');
            backdrop.classList.add('show');
            document.body.classList.add('mobile-menu-open');
            document.documentElement.classList.add('mobile-menu-open');
            menu.setAttribute('aria-hidden', 'false');
            openBtn.setAttribute('aria-expanded', 'true');
            if (bottomNav) bottomNav.classList.add('nav-hidden-by-menu');
        }

        openBtn.addEventListener('click', openMenu);
        closeBtn?.addEventListener('click', hardClose);
        backdrop.addEventListener('click', hardClose);

        menu.querySelectorAll('a, .mobile-menu-logout').forEach(function (el) {
            el.addEventListener('click', function () { setTimeout(hardClose, 30); });
        });

        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') hardClose();
        });

        // The drawer must always start closed, including Safari/PWA back-forward restore.
        hardClose();
        window.addEventListener('pageshow', hardClose);
        window.addEventListener('load', function () { setTimeout(hardClose, 100); });
    });
})();


(function () {
    function applySidebarMobileGuard() {
        const isMobileOrTablet = window.matchMedia('(max-width: 991.98px)').matches;
        document.querySelectorAll('aside.sidebar, aside.sildebar, aside.desktop-sidebar, aside.desktop-slidebar').forEach(function (el) {
            if (isMobileOrTablet) {
                el.dataset.sidebarGuardHidden = '1';
                el.style.setProperty('display', 'none', 'important');
                el.style.setProperty('visibility', 'hidden', 'important');
                el.setAttribute('aria-hidden', 'true');
            } else if (el.dataset.sidebarGuardHidden === '1') {
                el.style.removeProperty('display');
                el.style.removeProperty('visibility');
                el.removeAttribute('aria-hidden');
                delete el.dataset.sidebarGuardHidden;
            }
        });
    }

    if (document.readyState !== 'loading') applySidebarMobileGuard();
    else document.addEventListener('DOMContentLoaded', applySidebarMobileGuard);
    window.addEventListener('resize', applySidebarMobileGuard);
    window.addEventListener('pageshow', applySidebarMobileGuard);
})();
