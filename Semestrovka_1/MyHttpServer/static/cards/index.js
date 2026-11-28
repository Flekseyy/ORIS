(function () {
    'use strict';
    const PAGE_SIZE = 20;
    const SEARCH_DEBOUNCE_MS = 300;
    const BUTTON_DEBOUNCE_MS = 150;
    const root = document.querySelector('.decks_filters');
    const grid = document.querySelector('.decks_cards_content');

    if (root && grid) {
        const state = {
            page: Number(grid.dataset.page) || 0,
            totalPages: Number(grid.dataset.totalPages) || 0,
            loading: false,
            requestId: 0,
            controller: null,
            filters: { search: '', nations: [], types: [], rarities: [], kredits: [], set: '', sort: '', desc: false },
        };

        function el(tag, className, text) {
            const node = document.createElement(tag);
            if (className) node.className = className;
            if (text !== undefined) node.textContent = text;
            return node;
        }

        function debounce(fn, ms) {
            let timer;
            return (...args) => {
                clearTimeout(timer);
                timer = setTimeout(() => fn(...args), ms);
            };
        }

        const hasMore = () => state.page < state.totalPages;

        function filterParams() {
            const f = state.filters;
            const params = new URLSearchParams();
            if (f.search) params.set('search', f.search);
            for (const key of ['nations', 'types', 'rarities', 'kredits']) {
                if (f[key].length) params.set(key, f[key].join(','));
            }
            if (f.set) params.set('set', f.set);
            if (f.sort) params.set('sort', f.sort);
            if (f.desc) params.set('desc', 'true');
            return params;
        }

        function syncUrl() {
            const query = filterParams().toString();
            const newUrl = location.pathname + (query ? '?' + query : '');
            if (location.search !== (query ? '?' + query : '')) {
                history.replaceState(null, '', newUrl);
            }
        }
        
        function getCookie(name) {
            const value = `; ${document.cookie}`;
            const parts = value.split(`; ${name}=`);
            if (parts.length === 2) return decodeURIComponent(parts.pop().split(';').shift());
            return null;
        }

        function setCookie(name, value, days) {
            const d = new Date();
            d.setTime(d.getTime() + (days * 24 * 60 * 60 * 1000));
            document.cookie = `${name}=${encodeURIComponent(value)};expires=${d.toUTCString()};path=/`;
        }

        function saveFiltersToCookie() {
            setCookie('card_filters', JSON.stringify(state.filters), 30);
        }

        function updateActiveFiltersUI() {
            const container = document.getElementById('active-filters');
            if (!container) return;
            container.innerHTML = '';
            const f = state.filters;

            f.nations.forEach(n => addTag(container, n));
            f.types.forEach(t => addTag(container, t));
            f.rarities.forEach(r => addTag(container, r));
            f.kredits.forEach(k => addTag(container, `Kredits: ${k}`));
            if (f.set) addTag(container, `Set: ${f.set}`);
            if (f.search) addTag(container, `Search: "${f.search}"`);
        }

        function addTag(container, text) {
            const tag = document.createElement('div');
            tag.className = 'Tag_tag__H20Xn';
            tag.textContent = text;
            container.appendChild(tag);
        }

        function clearFilters() {
            state.filters = { search: '', nations: [], types: [], rarities: [], kredits: [], set: '', sort: '', desc: false };
            document.cookie = 'card_filters=;expires=Thu, 01 Jan 1970 00:00:00 GMT;path=/';
            syncUrl();
            restoreState();
            load(true);
        }

        async function load(reset) {
            if (!reset && (state.loading || !hasMore())) return;
            if (reset && state.controller) state.controller.abort();

            const id = ++state.requestId;
            const controller = new AbortController();
            state.controller = controller;
            state.loading = true;
            if (reset) showStatus('Загрузка…');

            const page = reset ? 1 : state.page + 1;
            const params = filterParams();
            params.set('page', String(page));
            params.set('pageSize', String(PAGE_SIZE));

            try {
                const response = await fetch('/cards/search?' + params, {
                    signal: controller.signal,
                    headers: { Accept: 'application/json' },
                    credentials: 'same-origin',
                });
                if (!response.ok) throw new Error('HTTP ' + response.status);
                const data = await response.json();
                if (id !== state.requestId) return;

                if (reset) grid.replaceChildren();
                grid.append(...data.items.map(createCard));
                state.page = data.page;
                state.totalPages = data.totalPages;
                
                const countEl = document.getElementById('card-count');
                if (countEl) countEl.textContent = data.total;

                showStatus(data.total === 0 ? 'Ничего не найдено' : '');
                saveFiltersToCookie(); // Сохраняем в куки после успешной загрузки
                syncUrl();
            } catch (error) {
                if (error.name === 'AbortError' || id !== state.requestId) return;
                console.error('Ошибка загрузки карточек:', error);
                showStatus('Не удалось загрузить карточки. Нажмите, чтобы повторить.', () => load(reset));
            } finally {
                if (id === state.requestId) {
                    state.loading = false;
                    fillViewport();
                }
            }
        }

        const reloadSoon = debounce(() => load(true), BUTTON_DEBOUNCE_MS);

        function createCard(card) {
            const box = el('div', 'Test-card-container');
            box.dataset.id = card.id;
            box.dataset.name = card.name || '';
            box.dataset.text = card.text || '';
            box.dataset.nation = card.nation || '';
            box.dataset.rarity = card.rarity || '';
            box.dataset.type = card.type || '';
            box.dataset.kredits = card.kredits ?? '';
            box.dataset.ops = card.operationCost ?? '';
            box.dataset.set = card.setName || card.setCode || '';
            const imageSource = card.imageUrl
                ? (card.imageUrl.startsWith('data:') ? card.imageUrl : `data:image/avif;base64,${card.imageUrl}`)
                : '';
            box.dataset.image = imageSource;
            if (imageSource) {
                const image = new Image();
                image.src = imageSource;
                image.alt = card.name || '';
                image.loading = 'lazy';
                box.append(image);
            } else {
                const stub = el('p', 'Test-card-noimage');
                stub.append(card.name || '', document.createElement('br'), 'Нет картинки');
                box.append(stub);
            }
            return box;
        }

        const status = el('div', 'cards-status');
        const sentinel = el('div', 'scroll-sentinel');
        grid.after(status, sentinel);

        function showStatus(text, onClick) {
            status.textContent = text;
            status.hidden = !text;
            status.onclick = onClick || null;
            status.style.cursor = onClick ? 'pointer' : '';
        }

        function fillViewport() {
            requestAnimationFrame(() => {
                const rect = sentinel.getBoundingClientRect();
                if (!state.loading && hasMore() && rect.top < window.innerHeight + 400) load(false);
            });
        }

        new IntersectionObserver((entries) => {
            if (entries.some((entry) => entry.isIntersecting)) load(false);
        }, { rootMargin: '400px' }).observe(sentinel);

        function toggleValue(list, value, on) {
            const without = list.filter((item) => item !== value);
            return on ? [...without, value] : without;
        }

        function bindToggleGroup(selector, key) {
            for (const button of root.querySelectorAll(selector)) {
                button.type = 'button';
                button.addEventListener('click', () => {
                    const on = button.getAttribute('aria-checked') !== 'true';
                    button.setAttribute('aria-checked', String(on));
                    state.filters[key] = toggleValue(state.filters[key], button.name, on);
                    saveFiltersToCookie();
                    updateActiveFiltersUI();
                    reloadSoon();
                });
            }
        }

        function kreditValue(box) {
            const number = parseInt(box.querySelector('.Cost_cost__primary__nX87c')?.textContent ?? '', 10);
            return Number.isNaN(number) ? null : number;
        }

        function bindKredits() {
            for (const box of root.querySelectorAll('.kredit-button')) {
                const value = kreditValue(box);
                if (value === null) continue;
                box.setAttribute('role', 'checkbox');
                box.setAttribute('tabindex', '0');
                box.setAttribute('aria-checked', 'false');
                box.dataset.value = String(value);
                const toggle = () => {
                    const on = box.getAttribute('aria-checked') !== 'true';
                    box.setAttribute('aria-checked', String(on));
                    state.filters.kredits = toggleValue(state.filters.kredits, value, on).sort((a, b) => a - b);
                    saveFiltersToCookie();
                    updateActiveFiltersUI();
                    reloadSoon();
                };
                box.addEventListener('click', toggle);
                box.addEventListener('keydown', (event) => {
                    if (event.key === 'Enter' || event.key === ' ') {
                        event.preventDefault();
                        toggle();
                    }
                });
            }
        }

        function bindSearch() {
            const input = root.querySelector('.filter-bar_item_layout_search-c input');
            if (!input) return;
            const apply = () => {
                const text = input.value.trim();
                if (text === state.filters.search) return;
                state.filters.search = text;
                saveFiltersToCookie();
                updateActiveFiltersUI();
                load(true);
            };
            input.addEventListener('input', debounce(apply, SEARCH_DEBOUNCE_MS));
            input.addEventListener('keydown', (event) => {
                if (event.key === 'Enter') apply();
            });
        }

        function bindSet() {
            const wrapper = root.querySelector('.filter-bar_item_layout_search-image');
            const triggerBtn = wrapper?.querySelector('button');
            const setsContainer = document.querySelector('.Sets');
            if (!triggerBtn || !setsContainer) return;
            triggerBtn.type = 'button';
            triggerBtn.setAttribute('aria-haspopup', 'listbox');
            const closeSets = () => {
                setsContainer.classList.remove('is-open');
                document.removeEventListener('click', onOutsideClick);
                document.removeEventListener('keydown', onEscape);
            };
            const onOutsideClick = (event) => {
                if (!wrapper.contains(event.target) && !setsContainer.contains(event.target)) {
                    closeSets();
                }
            };
            const onEscape = (event) => {
                if (event.key === 'Escape') closeSets();
            };
            const chooseSet = (setValue) => {
                state.filters.set = setValue;
                saveFiltersToCookie();
                updateActiveFiltersUI();
                triggerBtn.classList.toggle('is-active', setValue !== '');
                triggerBtn.title = setValue || 'Все сеты';
                setsContainer.querySelectorAll('.Sets_sets__option__7fLO9').forEach(btn => {
                    const isActive = (setValue === '' && btn.value === '-1') || btn.value === setValue;
                    btn.classList.toggle('Sets_active__QimHu', isActive);
                });
                closeSets();
                load(true);
            };
            triggerBtn.addEventListener('click', (e) => {
                e.stopPropagation();
                if (setsContainer.classList.contains('is-open')) {
                    closeSets();
                } else {
                    const rect = triggerBtn.getBoundingClientRect();
                    setsContainer.style.left = rect.left + 'px';
                    setsContainer.style.top = (rect.bottom + 5) + 'px';
                    setsContainer.classList.add('is-open');
                    setTimeout(() => {
                        document.addEventListener('click', onOutsideClick);
                        document.addEventListener('keydown', onEscape);
                    }, 0);
                }
            });
            setsContainer.querySelectorAll('.Sets_sets__option__7fLO9').forEach(btn => {
                btn.addEventListener('click', () => {
                    const val = btn.value === '-1' ? '' : btn.value;
                    chooseSet(val);
                });
            });
        }

        function restoreState() {
            const params = new URLSearchParams(location.search);
            if (params.toString() === '') {
                const saved = getCookie('card_filters');
                if (saved) {
                    try {
                        const parsed = JSON.parse(saved);
                        state.filters = { ...state.filters, ...parsed };
                    } catch (e) {
                        document.cookie = 'card_filters=;expires=Thu, 01 Jan 1970 00:00:00 GMT;path=/';
                    }
                }
            } else {
                saveFiltersToCookie();
            }

            syncUrl();

            const f = state.filters;
            const mark = (selector, list) => {
                const wanted = list.map((value) => String(value).toLowerCase());
                for (const button of root.querySelectorAll(selector)) {
                    button.setAttribute('aria-checked', String(wanted.includes(String(button.name).toLowerCase())));
                }
            };
            mark('.filter-bar_item_layout-nations .button-fillter', f.nations);
            mark('.filter-bar_item_layout-types .button-fillter', f.types);
            mark('.filter-bar_item_layout-rarity .RadioIcons_radio__button__Bv6Iv', f.rarities);
            for (const box of root.querySelectorAll('.kredit-button[data-value]')) {
                box.setAttribute('aria-checked', String(f.kredits.includes(Number(box.dataset.value))));
            }
            const input = root.querySelector('.filter-bar_item_layout_search-c input');
            if (input) input.value = f.search;
            const setButton = root.querySelector('.filter-bar_item_layout_search-image button');
            if (setButton) {
                setButton.classList.toggle('is-active', f.set !== '');
                setButton.title = f.set || 'Все сеты';
            }

            updateActiveFiltersUI();
        }

        const clearBtn = document.getElementById('clear-filters-btn');
        if (clearBtn) {
            clearBtn.addEventListener('click', (e) => {
                e.preventDefault();
                clearFilters();
            });
        }

        bindToggleGroup('.filter-bar_item_layout-nations .button-fillter', 'nations');
        bindToggleGroup('.filter-bar_item_layout-types .button-fillter', 'types');
        bindToggleGroup('.filter-bar_item_layout-rarity .RadioIcons_radio__button__Bv6Iv', 'rarities');
        bindKredits();
        bindSearch();
        bindSet();

        restoreState();

        if (state.totalPages === 0) {
            load(true);
        } else {
            fillViewport();
        }
    }

    (function initCardModal() {
        const cardModal = document.getElementById('card-modal');
        if (!cardModal) return;

        const cardModalClose = document.getElementById('card-modal-close');

        document.addEventListener('click', function (e) {
            const card = e.target.closest('.Test-card-container');
            if (!card) return;

            const d = card.dataset;

            const imgEl = cardModal.querySelector('#modal-card-image');
            if (imgEl) {
                if (d.image) {
                    imgEl.src = d.image;
                    imgEl.style.display = '';
                    imgEl.alt = d.name || '';
                } else {
                    imgEl.removeAttribute('src');
                    imgEl.style.display = 'none';
                }
            }

            const setEl = (id, val) => {
                const el = document.getElementById(id);
                if (el) el.textContent = val ?? '-';
            };

            setEl('modal-card-tagline', d.nation);
            setEl('modal-card-title', d.name);
            setEl('modal-card-text', d.text);
            setEl('modal-spec-nation', d.nation);
            setEl('modal-spec-type', d.type);
            setEl('modal-spec-kredits', d.kredits);
            setEl('modal-spec-ops', d.ops);
            setEl('modal-spec-set', d.set);

            const rarityEl = document.getElementById('modal-spec-rarity');
            if (rarityEl) {
                rarityEl.textContent = d.rarity ?? '-';
                rarityEl.setAttribute('data-rarity', d.rarity || 'Standard');
            }

            cardModal.classList.add('is-open');
            document.body.classList.add('modal-open');
        });

        const closeModal = () => {
            cardModal.classList.remove('is-open');
            document.body.classList.remove('modal-open');
        };

        cardModalClose?.addEventListener('click', closeModal);
        cardModal.querySelector('.card-modal__overlay')?.addEventListener('click', closeModal);

        document.addEventListener('keydown', (event) => {
            if (event.key === 'Escape' && cardModal.classList.contains('is-open'))
                closeModal();
        });
    })();
})();