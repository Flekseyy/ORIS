// Анимации, привязанные к игровым событиям. Каждая функция возвращает Promise,
// поэтому C# может выстраивать их строго по очереди.
window.fx = {
    el: id => document.getElementById(id),

    // летящая карта или эмодзи: от элемента fromId к элементу toId
    fly(fromId, toId, src, ms = 650, w = 80, h = 115) {
        return new Promise(resolve => {
            const a = fx.el(fromId), b = fx.el(toId);
            if (!a || !b) { resolve(); return; }
            const ra = a.getBoundingClientRect(), rb = b.getBoundingClientRect();
            const ax = ra.left + ra.width / 2, ay = ra.top + ra.height / 2;
            const bx = rb.left + rb.width / 2, by = rb.top + rb.height / 2;
            let node;
            if (src.startsWith('emoji:')) {
                node = document.createElement('div');
                node.textContent = src.substring(6);
                node.style.fontSize = Math.min(w, h) * 0.9 + 'px';
                node.style.textAlign = 'center';
                node.style.lineHeight = h + 'px';
            } else {
                node = document.createElement('img');
                node.src = src;
                node.style.objectFit = 'contain';
            }
            Object.assign(node.style, {
                position: 'fixed', left: (ax - w / 2) + 'px', top: (ay - h / 2) + 'px',
                width: w + 'px', height: h + 'px', zIndex: 9999, pointerEvents: 'none',
                filter: 'drop-shadow(0 8px 12px rgba(0,0,0,.7))'
            });
            document.body.appendChild(node);
            const dx = bx - ax, dy = by - ay;
            const anim = node.animate([
                { transform: 'translate(0,0) scale(.8) rotate(0deg)', opacity: 0.9 },
                { transform: `translate(${dx * 0.5}px,${dy * 0.5 - 60}px) scale(1.5) rotate(180deg)`, opacity: 1, offset: 0.55 },
                { transform: `translate(${dx}px,${dy}px) scale(1) rotate(360deg)`, opacity: 1 }
            ], { duration: ms, easing: 'cubic-bezier(.3,.7,.3,1)', fill: 'forwards' });
            anim.onfinish = () => { node.remove(); resolve(); };
        });
    },

    // тряска (потеря стойкости, выбывание)
    shake(id, amp = 10) {
        return new Promise(resolve => {
            const e = fx.el(id);
            if (!e) { resolve(); return; }
            const a = e.animate([
                { translate: '0 0' }, { translate: `${amp}px 0` }, { translate: `-${amp}px 0` },
                { translate: `${amp}px 0` }, { translate: `-${amp}px 0` }, { translate: '0 0' }
            ], { duration: 420, easing: 'ease-in-out' });
            a.onfinish = () => resolve();
        });
    },

    // короткая «пульсация» (карта легла на стол, кто-то пьёт)
    pulse(id) {
        return new Promise(resolve => {
            const e = fx.el(id);
            if (!e) { resolve(); return; }
            const a = e.animate([{ scale: '1' }, { scale: '1.15' }, { scale: '1' }],
                { duration: 320, easing: 'ease-out' });
            a.onfinish = () => resolve();
        });
    }
};
