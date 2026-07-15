// NikanCRM global client-side table sorting.
// Applies to ordinary data tables. Server-side sortable tables can opt out by adding data-no-client-sort="true".
(function () {
    'use strict';

    function toEnglishDigits(value) {
        return (value || '')
            .replace(/[۰-۹]/g, function (d) { return '۰۱۲۳۴۵۶۷۸۹'.indexOf(d).toString(); })
            .replace(/[٠-٩]/g, function (d) { return '٠١٢٣٤٥٦٧٨٩'.indexOf(d).toString(); });
    }

    function cleanText(text) {
        return toEnglishDigits((text || '')
            .replace(/\s+/g, ' ')
            .replace(/\u200c/g, ' ')
            .trim());
    }

    function parseDateValue(text) {
        var t = cleanText(text);
        var m = t.match(/(\d{4})[\/\-.](\d{1,2})[\/\-.](\d{1,2})/);
        if (!m) return null;
        var y = parseInt(m[1], 10);
        var mo = parseInt(m[2], 10);
        var d = parseInt(m[3], 10);
        if (!y || !mo || !d) return null;
        return (y * 10000) + (mo * 100) + d;
    }

    function parseNumberValue(text) {
        var t = cleanText(text)
            .replace(/[٬,]/g, '')
            .replace(/ریال|تومان|روز|نفر|عدد/g, '')
            .replace(/[^0-9.\-]/g, '')
            .trim();
        if (!t || t === '-' || t === '.') return null;
        var n = Number(t);
        return Number.isFinite(n) ? n : null;
    }

    function getCellSortValue(cell) {
        if (!cell) return { type: 'text', value: '' };
        var explicit = cell.getAttribute('data-sort-value');
        var text = explicit != null ? explicit : cell.innerText;
        text = cleanText(text);

        if (!text || text === '-' || text === '—') {
            return { type: 'empty', value: '' };
        }

        var dateValue = parseDateValue(text);
        if (dateValue !== null) {
            return { type: 'date', value: dateValue };
        }

        var numberValue = parseNumberValue(text);
        if (numberValue !== null && /\d/.test(cleanText(text))) {
            return { type: 'number', value: numberValue };
        }

        return { type: 'text', value: text };
    }

    function isActionHeader(headerText) {
        var t = (headerText || '').replace(/\s+/g, '').trim();
        return !t || [
            'عملیات', 'اقدامات', 'مشاهده', 'ویرایش', 'حذف', 'تماس', 'پرونده', 'فایل', 'انتخاب', '#'
        ].some(function (x) { return t === x; });
    }

    function isPagedServerTable(table) {
        if (!table) return false;
        if (table.getAttribute('data-client-sort-only') === 'true') return false;
        if (table.closest('[data-no-server-sort="true"]')) return false;
        return !!document.querySelector('.app-paging-panel');
    }

    function getServerSortKey(th) {
        var key = th.getAttribute('data-sort-key') || th.getAttribute('data-sort-by') || cleanText(th.innerText || th.textContent || '');
        key = key.replace(/[↕↑↓]/g, '').trim();
        return key;
    }

    function applyServerSort(th) {
        var key = getServerSortKey(th);
        if (!key || isActionHeader(key)) return;
        var url = new URL(window.location.href);
        var currentKey = url.searchParams.get('sortBy') || '';
        var currentDir = url.searchParams.get('sortDir') || 'asc';
        var nextDir = (currentKey === key && currentDir.toLowerCase() === 'asc') ? 'desc' : 'asc';
        url.searchParams.set('sortBy', key);
        url.searchParams.set('sortDir', nextDir);
        url.searchParams.set('page', '1');
        window.location.href = url.toString();
    }

    function markServerSortState(table) {
        var url = new URL(window.location.href);
        var currentKey = url.searchParams.get('sortBy') || '';
        var currentDir = (url.searchParams.get('sortDir') || '').toLowerCase();
        if (!currentKey) return;
        table.querySelectorAll('thead th.nikan-server-sortable').forEach(function (th) {
            var key = getServerSortKey(th);
            if (key === currentKey) {
                th.classList.add('sort-active', currentDir === 'desc' ? 'sort-desc' : 'sort-asc');
                th.setAttribute('aria-sort', currentDir === 'desc' ? 'descending' : 'ascending');
                var icon = th.querySelector('.client-sort-icon');
                if (icon) icon.className = 'bi ' + (currentDir === 'desc' ? 'bi-sort-down' : 'bi-sort-up') + ' client-sort-icon';
            }
        });
    }

    function canSortColumn(table, th, index) {
        if (!th || th.closest('[data-no-client-sort="true"]')) return false;
        if (th.getAttribute('data-sortable') === 'false') return false;
        if (th.querySelector('a.sortable-header')) return false; // already server-side sortable
        if (th.querySelector('.sortable-header')) return false;
        var label = cleanText(th.innerText || th.textContent || '');
        if (isActionHeader(label)) return false;
        var rows = Array.prototype.slice.call((table.tBodies[0] || {}).rows || []);
        return rows.some(function (row) {
            var cell = row.cells[index];
            return cell && cleanText(cell.innerText || cell.textContent || '').length > 0;
        });
    }

    function compareValues(a, b, dir) {
        var av = a.sortValue;
        var bv = b.sortValue;

        if (av.type === 'empty' && bv.type !== 'empty') return 1;
        if (bv.type === 'empty' && av.type !== 'empty') return -1;

        var result;
        if ((av.type === 'number' || av.type === 'date') && av.type === bv.type) {
            result = av.value - bv.value;
        } else {
            result = String(av.value).localeCompare(String(bv.value), 'fa', { numeric: true, sensitivity: 'base' });
        }

        if (result === 0) result = a.originalIndex - b.originalIndex;
        return dir === 'desc' ? -result : result;
    }

    function setHeaderState(table, activeTh, dir) {
        table.querySelectorAll('thead th.nikan-client-sortable').forEach(function (th) {
            th.classList.remove('sort-asc', 'sort-desc', 'sort-active');
            th.setAttribute('aria-sort', 'none');
            var icon = th.querySelector('.client-sort-icon');
            if (icon) icon.className = 'bi bi-arrow-down-up client-sort-icon';
        });
        activeTh.classList.add('sort-active', dir === 'asc' ? 'sort-asc' : 'sort-desc');
        activeTh.setAttribute('aria-sort', dir === 'asc' ? 'ascending' : 'descending');
        var activeIcon = activeTh.querySelector('.client-sort-icon');
        if (activeIcon) activeIcon.className = 'bi ' + (dir === 'asc' ? 'bi-sort-up' : 'bi-sort-down') + ' client-sort-icon';
    }

    function sortTableByColumn(table, th, index) {
        var tbody = table.tBodies[0];
        if (!tbody) return;

        var current = th.getAttribute('data-sort-dir');
        var dir = current === 'asc' ? 'desc' : 'asc';
        table.querySelectorAll('thead th.nikan-client-sortable').forEach(function (x) { x.removeAttribute('data-sort-dir'); });
        th.setAttribute('data-sort-dir', dir);

        var rows = Array.prototype.slice.call(tbody.rows).map(function (row, i) {
            return { row: row, originalIndex: i, sortValue: getCellSortValue(row.cells[index]) };
        });
        rows.sort(function (a, b) { return compareValues(a, b, dir); });
        rows.forEach(function (item) { tbody.appendChild(item.row); });
        setHeaderState(table, th, dir);
    }

    function enhanceTable(table) {
        if (!table || table.dataset.clientSortInitialized === 'true') return;
        if (table.getAttribute('data-no-client-sort') === 'true') return;
        var headRow = table.tHead && table.tHead.rows.length ? table.tHead.rows[table.tHead.rows.length - 1] : null;
        var tbody = table.tBodies && table.tBodies.length ? table.tBodies[0] : null;
        if (!headRow || !tbody || tbody.rows.length < 2) return;

        var serverMode = isPagedServerTable(table);

        Array.prototype.forEach.call(headRow.cells, function (th, index) {
            if (!canSortColumn(table, th, index)) return;
            th.classList.add(serverMode ? 'nikan-server-sortable' : 'nikan-client-sortable');
            th.setAttribute('role', 'button');
            th.setAttribute('tabindex', '0');
            th.setAttribute('aria-sort', 'none');

            if (!th.querySelector('.client-sort-icon')) {
                var icon = document.createElement('i');
                icon.className = 'bi bi-arrow-down-up client-sort-icon';
                icon.setAttribute('aria-hidden', 'true');
                th.appendChild(document.createTextNode(' '));
                th.appendChild(icon);
            }

            th.addEventListener('click', function (e) {
                if (e.target && e.target.closest('a, button, input, select, textarea')) return;
                if (serverMode) applyServerSort(th);
                else sortTableByColumn(table, th, index);
            });
            th.addEventListener('keydown', function (e) {
                if (e.key === 'Enter' || e.key === ' ') {
                    e.preventDefault();
                    if (serverMode) applyServerSort(th);
                    else sortTableByColumn(table, th, index);
                }
            });
        });

        if (serverMode) markServerSortState(table);
        table.dataset.clientSortInitialized = 'true';
    }

    function enhanceAllTables(root) {
        (root || document).querySelectorAll('table').forEach(enhanceTable);
    }

    document.addEventListener('DOMContentLoaded', function () { enhanceAllTables(document); });
    document.addEventListener('nikan:content-updated', function (e) { enhanceAllTables(e.detail && e.detail.root ? e.detail.root : document); });
    window.NikanTableSort = { refresh: enhanceAllTables };
})();
