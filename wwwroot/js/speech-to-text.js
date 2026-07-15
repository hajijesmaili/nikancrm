(() => {
  const SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;

  function getBrowserInfo() {
    const ua = navigator.userAgent || '';
    const platform = navigator.platform || '';
    const isIOS = /iPad|iPhone|iPod/.test(ua) || (platform === 'MacIntel' && navigator.maxTouchPoints > 1);
    const isAndroid = /Android/i.test(ua);
    const isFirefox = /Firefox|FxiOS/i.test(ua);
    const isEdge = /Edg|EdgiOS|EdgA/i.test(ua);
    const isChrome = /Chrome|CriOS|Chromium/i.test(ua) && !isEdge;
    const isSafari = /Safari/i.test(ua) && !isChrome && !isEdge && !/Android/i.test(ua);
    const isMobile = isIOS || isAndroid || /Mobi/i.test(ua);
    return { isIOS, isAndroid, isFirefox, isEdge, isChrome, isSafari, isMobile };
  }

  function getUnsupportedMessage() {
    const b = getBrowserInfo();

    if (b.isIOS && b.isSafari) {
      return 'در iPhone / Safari تبدیل مستقیم گفتار به متن پشتیبانی نمی‌شود. داخل همین کادر متن بزنید و از دکمه میکروفون کیبورد آیفون برای دیکته فارسی استفاده کنید.';
    }

    if (b.isMobile) {
      return 'تبدیل مستقیم گفتار به متن در این مرورگر فعال نیست. می‌توانید داخل کادر متن بزنید و از میکروفون کیبورد موبایل استفاده کنید.';
    }

    return 'تبدیل گفتار به متن در این مرورگر دسکتاپ پشتیبانی نمی‌شود. برای استفاده مستقیم از این قابلیت، لطفاً با Chrome یا Edge تست کنید.';
  }

  function showSpeechNotice(message) {
    let box = document.querySelector('.speech-notice');
    if (!box) {
      box = document.createElement('div');
      box.className = 'speech-notice';
      document.body.appendChild(box);
    }
    box.textContent = message;
    box.classList.add('show');
    clearTimeout(window.__speechNoticeTimer);
    window.__speechNoticeTimer = setTimeout(() => box.classList.remove('show'), 5500);
  }

  function insertAtEnd(textarea, text) {
    const sep = textarea.value.trim() ? ' ' : '';
    textarea.value = textarea.value + sep + text;
    textarea.dispatchEvent(new Event('input', { bubbles: true }));
    textarea.dispatchEvent(new Event('change', { bubbles: true }));
  }

  function wrapTextarea(textarea) {
    if (textarea.dataset.speechReady === '1') return null;
    textarea.dataset.speechReady = '1';

    const wrapper = document.createElement('div');
    wrapper.className = 'speech-wrapper';
    textarea.parentNode.insertBefore(wrapper, textarea);
    wrapper.appendChild(textarea);
    return wrapper;
  }

  document.querySelectorAll('textarea').forEach((textarea) => {
    const wrapper = wrapTextarea(textarea);
    if (!wrapper) return;

    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'speech-btn';
    wrapper.appendChild(btn);

    const unsupportedMessage = getUnsupportedMessage();
    const browserInfo = getBrowserInfo();

    if (!SpeechRecognition || (browserInfo.isIOS && browserInfo.isSafari)) {
      btn.innerHTML = '<i class="bi bi-mic"></i> راهنمای گفتار';
      btn.classList.add('speech-help');
      btn.addEventListener('click', () => {
        textarea.focus();
        showSpeechNotice(unsupportedMessage);
      });
      return;
    }

    btn.innerHTML = '<i class="bi bi-mic"></i> گفتار به متن';

    let recognition;
    try {
      recognition = new SpeechRecognition();
      recognition.lang = 'fa-IR';
      recognition.continuous = false;
      recognition.interimResults = false;
    } catch {
      btn.innerHTML = '<i class="bi bi-mic"></i> راهنمای گفتار';
      btn.classList.add('speech-help');
      btn.addEventListener('click', () => {
        textarea.focus();
        showSpeechNotice(unsupportedMessage);
      });
      return;
    }

    recognition.onstart = () => {
      btn.classList.add('recording');
      btn.innerHTML = '<i class="bi bi-record-circle"></i> در حال شنیدن...';
    };

    recognition.onend = () => {
      btn.classList.remove('recording');
      btn.innerHTML = '<i class="bi bi-mic"></i> گفتار به متن';
    };

    recognition.onerror = (event) => {
      btn.classList.remove('recording');
      btn.innerHTML = '<i class="bi bi-mic"></i> گفتار به متن';

      if (event && event.error === 'not-allowed') {
        showSpeechNotice('دسترسی میکروفون داده نشده است. اجازه میکروفون را در مرورگر فعال کنید.');
      } else if (event && event.error === 'no-speech') {
        showSpeechNotice('صدایی تشخیص داده نشد. دوباره امتحان کنید.');
      } else {
        showSpeechNotice('گفتار به متن در این مرورگر در دسترس نیست. در موبایل می‌توانید از میکروفون کیبورد استفاده کنید.');
      }
    };

    recognition.onresult = (event) => {
      if (!event.results || !event.results[0] || !event.results[0][0]) return;
      insertAtEnd(textarea, event.results[0][0].transcript);
    };

    btn.addEventListener('click', () => {
      try {
        recognition.start();
      } catch {
        showSpeechNotice('میکروفون قبلاً فعال شده است؛ چند لحظه صبر کنید و دوباره بزنید.');
      }
    });
  });
})();
