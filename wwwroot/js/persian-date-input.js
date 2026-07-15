(function () {
    const faDigits = '۰۱۲۳۴۵۶۷۸۹';
    const enDigits = '0123456789';

    function toEnglishDigits(value) {
        return (value || '').toString()
            .replace(/[۰-۹]/g, d => enDigits[faDigits.indexOf(d)])
            .replace(/[٠-٩]/g, d => '٠١٢٣٤٥٦٧٨٩'.indexOf(d));
    }

    function toPersianDigits(value) {
        return (value || '').toString().replace(/[0-9]/g, d => faDigits[d]);
    }

    function div(a, b) { return ~~(a / b); }

    function jalCal(jy) {
        const breaks = [-61, 9, 38, 199, 426, 686, 756, 818, 1111, 1181, 1210, 1635, 2060, 2097, 2192, 2262, 2324, 2394, 2456, 3178];
        let bl = breaks.length, gy = jy + 621, leapJ = -14, jp = breaks[0], jm, jump, leap, n, i;
        if (jy < jp || jy >= breaks[bl - 1]) throw new Error('Invalid Jalaali year ' + jy);
        for (i = 1; i < bl; i += 1) {
            jm = breaks[i];
            jump = jm - jp;
            if (jy < jm) break;
            leapJ = leapJ + div(jump, 33) * 8 + div(jump % 33, 4);
            jp = jm;
        }
        n = jy - jp;
        leapJ = leapJ + div(n, 33) * 8 + div((n % 33) + 3, 4);
        if (jump % 33 === 4 && jump - n === 4) leapJ += 1;
        const leapG = div(gy, 4) - div((div(gy, 100) + 1) * 3, 4) - 150;
        const march = 20 + leapJ - leapG;
        if (jump - n < 6) n = n - jump + div(jump + 4, 33) * 33;
        leap = (((n + 1) % 33) - 1) % 4;
        if (leap === -1) leap = 4;
        return { leap, gy, march };
    }

    function g2d(gy, gm, gd) {
        let d = div((gy + div(gm - 8, 6) + 100100) * 1461, 4) + div(153 * ((gm + 9) % 12) + 2, 5) + gd - 34840408;
        d = d - div(div(gy + 100100 + div(gm - 8, 6), 100) * 3, 4) + 752;
        return d;
    }

    function d2g(jdn) {
        let j = 4 * jdn + 139361631;
        j = j + div(div(4 * jdn + 183187720, 146097) * 3, 4) * 4 - 3908;
        const i = div((j % 1461), 4) * 5 + 308;
        const gd = div((i % 153), 5) + 1;
        const gm = ((div(i, 153) % 12) + 1);
        const gy = div(j, 1461) - 100100 + div(8 - gm, 6);
        return { gy, gm, gd };
    }

    function j2d(jy, jm, jd) {
        const r = jalCal(jy);
        return g2d(r.gy, 3, r.march) + (jm - 1) * 31 - div(jm, 7) * (jm - 7) + jd - 1;
    }

    function d2j(jdn) {
        const gy = d2g(jdn).gy;
        let jy = gy - 621;
        const r = jalCal(jy);
        const jdn1f = g2d(gy, 3, r.march);
        let k = jdn - jdn1f;
        let jm, jd;
        if (k >= 0) {
            if (k <= 185) {
                jm = 1 + div(k, 31);
                jd = (k % 31) + 1;
                return { jy, jm, jd };
            }
            k -= 186;
        } else {
            jy -= 1;
            k += 179;
            if (r.leap === 1) k += 1;
        }
        jm = 7 + div(k, 30);
        jd = (k % 30) + 1;
        return { jy, jm, jd };
    }

    function toGregorian(jy, jm, jd) { return d2g(j2d(jy, jm, jd)); }
    function toJalali(gy, gm, gd) { return d2j(g2d(gy, gm, gd)); }
    function pad(n) { return String(n).padStart(2, '0'); }

    function parsePersianDateText(text) {
        const t = toEnglishDigits(text).trim();
        const m = t.match(/^(\d{4})[\/\-.](\d{1,2})[\/\-.](\d{1,2})(?:\s+(\d{1,2}):(\d{1,2}))?$/);
        if (!m) return null;
        return { jy: +m[1], jm: +m[2], jd: +m[3], hh: +(m[4] || 0), mm: +(m[5] || 0) };
    }

    function setHiddenFromVisible(input) {
        const targetId = input.dataset.target;
        const hidden = document.getElementById(targetId);
        if (!hidden) return;
        const parsed = parsePersianDateText(input.value);
        if (!parsed) {
            hidden.value = '';
            return;
        }
        const g = toGregorian(parsed.jy, parsed.jm, parsed.jd);
        if (input.dataset.type === 'datetime') {
            hidden.value = `${g.gy}-${pad(g.gm)}-${pad(g.gd)}T${pad(parsed.hh)}:${pad(parsed.mm)}`;
            input.value = toPersianDigits(`${parsed.jy}/${pad(parsed.jm)}/${pad(parsed.jd)} ${pad(parsed.hh)}:${pad(parsed.mm)}`);
        } else {
            hidden.value = `${g.gy}-${pad(g.gm)}-${pad(g.gd)}`;
            input.value = toPersianDigits(`${parsed.jy}/${pad(parsed.jm)}/${pad(parsed.jd)}`);
        }
    }

    function syncVisibleFromHidden(input) {
        const hidden = document.getElementById(input.dataset.target);
        if (!hidden || !hidden.value) return;
        const m = hidden.value.match(/^(\d{4})-(\d{2})-(\d{2})(?:T(\d{2}):(\d{2}))?/);
        if (!m) return;
        const j = toJalali(+m[1], +m[2], +m[3]);
        if (input.dataset.type === 'datetime') {
            input.value = toPersianDigits(`${j.jy}/${pad(j.jm)}/${pad(j.jd)} ${m[4] || '00'}:${m[5] || '00'}`);
        } else {
            input.value = toPersianDigits(`${j.jy}/${pad(j.jm)}/${pad(j.jd)}`);
        }
    }

    let activePicker = null;

    function closePicker() {
        if (activePicker) activePicker.remove();
        activePicker = null;
    }

    function monthLength(jy, jm) {
        if (jm <= 6) return 31;
        if (jm <= 11) return 30;
        return jalCal(jy).leap === 0 ? 30 : 29;
    }

    function renderPicker(input, jy, jm) {
        closePicker();
        const rect = input.getBoundingClientRect();
        const picker = document.createElement('div');
        picker.className = 'persian-date-picker';
        picker.style.top = `${window.scrollY + rect.bottom + 6}px`;
        picker.style.left = `${window.scrollX + rect.left}px`;

        const monthNames = ['فروردین', 'اردیبهشت', 'خرداد', 'تیر', 'مرداد', 'شهریور', 'مهر', 'آبان', 'آذر', 'دی', 'بهمن', 'اسفند'];
        const header = document.createElement('div');
        header.className = 'pdp-header';
        header.innerHTML = `<button type="button" data-nav="next">›</button><strong>${monthNames[jm - 1]} ${toPersianDigits(jy)}</strong><button type="button" data-nav="prev">‹</button>`;
        picker.appendChild(header);

        const grid = document.createElement('div');
        grid.className = 'pdp-grid';
        ['ش', 'ی', 'د', 'س', 'چ', 'پ', 'ج'].forEach(d => {
            const el = document.createElement('span'); el.className = 'pdp-week'; el.textContent = d; grid.appendChild(el);
        });
        const firstG = toGregorian(jy, jm, 1);
        const jsDate = new Date(firstG.gy, firstG.gm - 1, firstG.gd);
        const start = (jsDate.getDay() + 1) % 7;
        for (let i = 0; i < start; i++) grid.appendChild(document.createElement('span'));
        const len = monthLength(jy, jm);
        for (let d = 1; d <= len; d++) {
            const btn = document.createElement('button');
            btn.type = 'button';
            btn.textContent = toPersianDigits(d);
            btn.dataset.day = d;
            grid.appendChild(btn);
        }
        picker.appendChild(grid);

        if (input.dataset.type === 'datetime') {
            const time = document.createElement('div');
            time.className = 'pdp-time';
            time.innerHTML = `<input type="number" min="0" max="23" value="${new Date().getHours()}" aria-label="ساعت" />:<input type="number" min="0" max="59" value="${new Date().getMinutes()}" aria-label="دقیقه" />`;
            picker.appendChild(time);
        }

        picker.addEventListener('click', function (e) {
            const nav = e.target.getAttribute('data-nav');
            if (nav) {
                let ny = jy, nm = jm + (nav === 'next' ? 1 : -1);
                if (nm > 12) { nm = 1; ny++; }
                if (nm < 1) { nm = 12; ny--; }
                renderPicker(input, ny, nm);
                return;
            }
            const day = e.target.getAttribute('data-day');
            if (day) {
                let hh = 0, mm = 0;
                if (input.dataset.type === 'datetime') {
                    const nums = picker.querySelectorAll('.pdp-time input');
                    hh = Math.max(0, Math.min(23, parseInt(nums[0].value || '0', 10)));
                    mm = Math.max(0, Math.min(59, parseInt(nums[1].value || '0', 10)));
                    input.value = toPersianDigits(`${jy}/${pad(jm)}/${pad(day)} ${pad(hh)}:${pad(mm)}`);
                } else {
                    input.value = toPersianDigits(`${jy}/${pad(jm)}/${pad(day)}`);
                }
                setHiddenFromVisible(input);
                closePicker();
            }
        });

        document.body.appendChild(picker);
        activePicker = picker;
    }

    function openPicker(input) {
        let parsed = parsePersianDateText(input.value);
        if (!parsed) {
            const now = new Date();
            const j = toJalali(now.getFullYear(), now.getMonth() + 1, now.getDate());
            parsed = { jy: j.jy, jm: j.jm, jd: j.jd };
        }
        renderPicker(input, parsed.jy, parsed.jm);
    }

    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('.persian-date-input').forEach(input => {
            syncVisibleFromHidden(input);
            input.addEventListener('focus', () => openPicker(input));
            input.addEventListener('click', () => openPicker(input));
            input.addEventListener('change', () => setHiddenFromVisible(input));
            input.addEventListener('blur', () => setTimeout(() => setHiddenFromVisible(input), 150));
        });
        document.addEventListener('click', e => {
            if (!e.target.closest('.persian-date-picker') && !e.target.classList.contains('persian-date-input')) closePicker();
        });
        document.querySelectorAll('form').forEach(form => {
            form.addEventListener('submit', () => {
                form.querySelectorAll('.persian-date-input').forEach(setHiddenFromVisible);
            });
        });
    });
})();
