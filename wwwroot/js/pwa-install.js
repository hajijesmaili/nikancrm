(() => {
  const swVersion = 'pwa-mobile-only-v6';
  if ('serviceWorker' in navigator) {
    window.addEventListener('load', () => navigator.serviceWorker.register('/service-worker.js?v=' + swVersion).catch(() => {}));
  }

  let deferredPrompt = null;
  const box = document.getElementById('pwaInstallBox');
  const installBtn = document.getElementById('pwaInstallBtn');
  const closeBtn = document.getElementById('pwaInstallClose');
  const isLoginPage = document.body.classList.contains('login-page');
  const isStandalone = window.matchMedia('(display-mode: standalone)').matches || window.navigator.standalone;
  const closeKey = 'pwaInstallClosed_' + swVersion;

  const hideInstallBox = () => {
    if (!box) return;
    box.classList.add('d-none');
    box.hidden = true;
  };

  const isMobileInstallContext = () => {
    const uaMobile = /Android|iPhone|iPad|iPod|Windows Phone|Mobile/i.test(navigator.userAgent);
    const smallScreen = window.matchMedia('(max-width: 768px)').matches;
    const coarsePointer = window.matchMedia('(pointer: coarse)').matches;
    return uaMobile || (smallScreen && coarsePointer) || smallScreen;
  };

  const showInstallBox = () => {
    // The install message must appear only before login and only in mobile/tablet context.
    if (!box || !isLoginPage || isStandalone || !isMobileInstallContext() || localStorage.getItem(closeKey) === '1') {
      hideInstallBox();
      return;
    }
    box.classList.remove('d-none');
    box.hidden = false;
  };

  window.addEventListener('beforeinstallprompt', (e) => {
    e.preventDefault();
    deferredPrompt = e;
    if (installBtn) installBtn.textContent = 'نصب برنامه';
    showInstallBox();
  });

  window.addEventListener('load', () => setTimeout(showInstallBox, 250));
  window.addEventListener('resize', showInstallBox);

  installBtn?.addEventListener('click', async () => {
    if (deferredPrompt) {
      deferredPrompt.prompt();
      await deferredPrompt.userChoice.catch(() => {});
      deferredPrompt = null;
      return;
    }

    const isiOS = /iPhone|iPad|iPod/i.test(navigator.userAgent);
    const isAndroid = /Android/i.test(navigator.userAgent);

    if (isiOS) {
      alert('برای نصب در iPhone: دکمه Share مرورگر Safari را بزنید و گزینه Add to Home Screen را انتخاب کنید.');
    } else if (isAndroid) {
      alert('برای نصب در Android: از منوی مرورگر گزینه Install app یا Add to Home screen را انتخاب کنید.');
    } else {
      alert('این پیام نصب فقط برای موبایل فعال است. لطفاً با موبایل یا حالت موبایل مرورگر تست کنید.');
    }
  });

  closeBtn?.addEventListener('click', () => {
    localStorage.setItem(closeKey, '1');
    hideInstallBox();
  });
})();
