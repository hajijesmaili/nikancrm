
// Patient record mobile select tabs
(function () {
    document.addEventListener('DOMContentLoaded', function () {
        var select = document.querySelector('.patient-tab-select');
        if (!select || typeof bootstrap === 'undefined') return;
        select.addEventListener('change', function () {
            var target = document.querySelector('[data-bs-target="' + select.value + '"]');
            if (target) {
                bootstrap.Tab.getOrCreateInstance(target).show();
            } else {
                var pane = document.querySelector(select.value);
                if (pane) {
                    document.querySelectorAll('.tab-pane').forEach(function (x) { x.classList.remove('show', 'active'); });
                    pane.classList.add('show', 'active');
                }
            }
        });
        document.querySelectorAll('[data-bs-toggle="pill"][data-bs-target]').forEach(function (btn) {
            btn.addEventListener('shown.bs.tab', function (e) {
                if (e.target && e.target.dataset && e.target.dataset.bsTarget) {
                    select.value = e.target.dataset.bsTarget;
                }
            });
        });
    });
})();

// Keep unified patient command toolbar active state in sync after tab changes and AJAX/partial updates.
(function () {
    function syncPatientCommandToolbar(target) {
        if (!target) return;
        document.querySelectorAll('.patient-command-group').forEach(function (x) { x.classList.remove('active'); });
        document.querySelectorAll('.patient-tab-command').forEach(function (x) { x.classList.remove('active'); x.setAttribute('aria-selected', 'false'); });
        var btn = document.querySelector('.patient-tab-command[data-bs-target="' + target + '"]');
        if (btn) {
            btn.classList.add('active');
            btn.setAttribute('aria-selected', 'true');
            var group = btn.closest('.patient-command-group');
            if (group) group.classList.add('active');
        }
    }
    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('[data-bs-toggle="pill"][data-bs-target]').forEach(function (btn) {
            btn.addEventListener('shown.bs.tab', function (e) {
                if (e.target && e.target.dataset && e.target.dataset.bsTarget) {
                    syncPatientCommandToolbar(e.target.dataset.bsTarget);
                }
            });
        });
        syncPatientCommandToolbar('#hospitalizations');
        if (window.bootstrap && bootstrap.Tooltip) {
            document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (el) {
                bootstrap.Tooltip.getOrCreateInstance(el);
            });
        }
    });
})();

// Money inputs: show grouped thousands while typing, submit raw number to server.
(function () {
    var faDigits = '۰۱۲۳۴۵۶۷۸۹';
    var arDigits = '٠١٢٣٤٥٦٧٨٩';

    function toEnglishDigits(value) {
        return (value || '').toString()
            .replace(/[۰-۹]/g, function (d) { return faDigits.indexOf(d); })
            .replace(/[٠-٩]/g, function (d) { return arDigits.indexOf(d); });
    }

    function onlyNumber(value) {
        return toEnglishDigits(value).replace(/[^0-9.]/g, '');
    }

    function formatMoney(value) {
        var raw = onlyNumber(value);
        if (!raw) return '';
        var parts = raw.split('.');
        var intPart = parts[0].replace(/^0+(?=\d)/, '');
        intPart = intPart.replace(/\B(?=(\d{3})+(?!\d))/g, ',');
        return parts.length > 1 ? intPart + '.' + parts.slice(1).join('') : intPart;
    }

    function initMoneyInput(input) {
        input.setAttribute('inputmode', 'numeric');
        input.setAttribute('autocomplete', 'off');
        input.removeAttribute('data-val-number');
        input.value = formatMoney(input.value);
        input.addEventListener('input', function () {
            var oldLength = input.value.length;
            input.value = formatMoney(input.value);
            try {
                var delta = input.value.length - oldLength;
                var pos = input.selectionStart || input.value.length;
                input.setSelectionRange(Math.max(0, pos + delta), Math.max(0, pos + delta));
            } catch (_) { }
        });
        input.addEventListener('blur', function () {
            input.value = formatMoney(input.value);
        });
    }

    function stripMoneyInputs(form) {
        form.querySelectorAll('.money-input').forEach(function (input) {
            input.value = onlyNumber(input.value);
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('.money-input').forEach(initMoneyInput);
        document.querySelectorAll('form').forEach(function (form) {
            form.addEventListener('submit', function () { stripMoneyInputs(form); }, true);
        });
    });
})();
