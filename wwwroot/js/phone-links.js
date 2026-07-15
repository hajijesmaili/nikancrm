(function () {
    function toEnglishDigits(value) {
        if (!value) return '';
        return String(value)
            .replace(/[۰-۹]/g, function (d) { return '۰۱۲۳۴۵۶۷۸۹'.indexOf(d); })
            .replace(/[٠-٩]/g, function (d) { return '٠١٢٣٤٥٦٧٨٩'.indexOf(d); });
    }

    function normalizePhone(value) {
        let phone = toEnglishDigits(value)
            .replace(/[\s\-()]/g, '')
            .replace(/[^0-9+]/g, '');

        if (phone.startsWith('0098')) {
            phone = '+98' + phone.substring(4);
        } else if (phone.startsWith('98') && phone.length === 12) {
            phone = '+98' + phone.substring(2);
        } else if (phone.startsWith('09') && phone.length === 11) {
            phone = '+98' + phone.substring(1);
        }

        return phone;
    }

    function shouldSkipNode(node) {
        const parent = node.parentElement;
        if (!parent) return true;
        const skipTags = ['A', 'SCRIPT', 'STYLE', 'TEXTAREA', 'INPUT', 'SELECT', 'BUTTON', 'OPTION'];
        if (skipTags.includes(parent.tagName)) return true;
        if (parent.closest('a, script, style, textarea, input, select, button, option')) return true;
        return false;
    }

    function linkifyPhoneNumbers(root) {
        const phoneRegex = /(?:\+?۹۸|\+?98|۰۰۹۸|0098|۰|0)?[\s\-()]*[۹9][\s\-()]*[۰-۹0-9][\s\-()]*[۰-۹0-9][\s\-()]*[۰-۹0-9][\s\-()]*[۰-۹0-9][\s\-()]*[۰-۹0-9][\s\-()]*[۰-۹0-9][\s\-()]*[۰-۹0-9][\s\-()]*[۰-۹0-9][\s\-()]*[۰-۹0-9]/g;
        const walker = document.createTreeWalker(root || document.body, NodeFilter.SHOW_TEXT, {
            acceptNode: function (node) {
                if (shouldSkipNode(node)) return NodeFilter.FILTER_REJECT;
                if (!phoneRegex.test(node.nodeValue)) return NodeFilter.FILTER_REJECT;
                phoneRegex.lastIndex = 0;
                return NodeFilter.FILTER_ACCEPT;
            }
        });

        const nodes = [];
        while (walker.nextNode()) nodes.push(walker.currentNode);

        nodes.forEach(function (textNode) {
            const text = textNode.nodeValue;
            phoneRegex.lastIndex = 0;
            let match;
            let lastIndex = 0;
            const fragment = document.createDocumentFragment();
            let changed = false;

            while ((match = phoneRegex.exec(text)) !== null) {
                const matchedText = match[0];
                const normalized = normalizePhone(matchedText);
                const normalizedDigits = normalized.replace(/\D/g, '');

                if (!(normalized.startsWith('+98') && normalizedDigits.length === 12)) {
                    continue;
                }

                fragment.appendChild(document.createTextNode(text.substring(lastIndex, match.index)));

                const link = document.createElement('a');
                link.href = 'tel:' + normalized;
                link.className = 'phone-call-link';
                link.dir = 'ltr';
                link.innerHTML = '<i class="bi bi-telephone"></i><span>' + matchedText + '</span>';
                link.title = 'تماس با ' + matchedText;
                fragment.appendChild(link);

                lastIndex = match.index + matchedText.length;
                changed = true;
            }

            if (changed) {
                fragment.appendChild(document.createTextNode(text.substring(lastIndex)));
                textNode.parentNode.replaceChild(fragment, textNode);
            }
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        linkifyPhoneNumbers(document.body);
    });

    window.NikanPhoneLinks = {
        refresh: linkifyPhoneNumbers,
        normalize: normalizePhone
    };
})();
