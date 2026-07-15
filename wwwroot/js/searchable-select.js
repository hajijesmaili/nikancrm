(function () {
    function enhanceSelect(select) {
        if (!select || select.dataset.searchableReady === '1' || select.multiple) return;
        if (select.options.length < 2) return;
        select.dataset.searchableReady = '1';

        const wrapper = document.createElement('div');
        wrapper.className = 'searchable-select';
        select.parentNode.insertBefore(wrapper, select);
        wrapper.appendChild(select);
        select.classList.add('searchable-original');

        const button = document.createElement('button');
        button.type = 'button';
        button.className = 'searchable-button';
        button.textContent = select.options[select.selectedIndex]?.text || 'انتخاب کنید';
        wrapper.appendChild(button);

        const panel = document.createElement('div');
        panel.className = 'searchable-panel d-none';
        const search = document.createElement('input');
        search.type = 'text';
        search.className = 'searchable-input';
        search.placeholder = 'جستجو...';
        panel.appendChild(search);
        const list = document.createElement('div');
        list.className = 'searchable-list';
        panel.appendChild(list);
        wrapper.appendChild(panel);

        const render = function () {
            const q = (search.value || '').trim().toLowerCase();
            list.innerHTML = '';
            Array.from(select.options).forEach(opt => {
                const text = opt.text || '';
                if (q && !text.toLowerCase().includes(q)) return;
                const item = document.createElement('button');
                item.type = 'button';
                item.className = 'searchable-option' + (opt.selected ? ' active' : '');
                item.textContent = text;
                item.addEventListener('click', () => {
                    select.value = opt.value;
                    select.dispatchEvent(new Event('change', { bubbles: true }));
                    button.textContent = text || 'انتخاب کنید';
                    panel.classList.add('d-none');
                });
                list.appendChild(item);
            });
            if (!list.children.length) {
                const empty = document.createElement('div');
                empty.className = 'searchable-empty';
                empty.textContent = 'نتیجه‌ای یافت نشد';
                list.appendChild(empty);
            }
        };

        button.addEventListener('click', () => {
            document.querySelectorAll('.searchable-panel').forEach(x => { if (x !== panel) x.classList.add('d-none'); });
            panel.classList.toggle('d-none');
            search.value = '';
            render();
            setTimeout(() => search.focus(), 20);
        });
        search.addEventListener('input', render);
        select.addEventListener('change', () => button.textContent = select.options[select.selectedIndex]?.text || 'انتخاب کنید');
        document.addEventListener('click', (e) => { if (!wrapper.contains(e.target)) panel.classList.add('d-none'); });
    }

    function enhanceAll(root) {
        (root || document).querySelectorAll('select.form-select').forEach(enhanceSelect);
    }

    document.addEventListener('DOMContentLoaded', function () {
        enhanceAll(document);
    });
    document.addEventListener('nikan:content-updated', function (e) {
        enhanceAll(e.detail && e.detail.root ? e.detail.root : document);
    });
    window.NikanSearchableSelect = { refresh: enhanceAll };
})();
