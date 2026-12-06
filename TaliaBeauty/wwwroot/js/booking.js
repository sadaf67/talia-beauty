// ویزارد رزرو آنلاین: خدمت ← پزشک ← روز و ساعت خالی ← مشخصات
(() => {
    const form = document.getElementById('bookingForm');
    if (!form) return;
    const en = form.dataset.lang === 'en';
    const $ = s => form.querySelector(s);
    const $$ = s => [...form.querySelectorAll(s)];
    const T = en
        ? { full: 'Fully booked', closed: 'Closed', slots: 'times', none: 'No free time on this day. Please choose another day.', load: 'Loading…', err: 'Could not load times. Please try again.', morning: 'Morning', afternoon: 'Afternoon', evening: 'Evening', any: 'First available' }
        : { full: 'تکمیل', closed: 'تعطیل', slots: 'وقت', none: 'در این روز وقت خالی نیست؛ لطفاً روز دیگری انتخاب کنید.', load: 'در حال بارگذاری…', err: 'دریافت ساعت‌ها ناموفق بود؛ دوباره تلاش کنید.', morning: 'صبح', afternoon: 'بعدازظهر', evening: 'عصر', any: 'اولین فرد آزاد' };
    const fa = n => en ? String(n) : String(n).replace(/\d/g, d => '۰۱۲۳۴۵۶۷۸۹'[d]);
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const S = { service: +$('#fServiceId').value || 0, practitioner: +$('#fPractitionerId').value || 0, date: '', minute: null, slotPeople: [] };
    const sum = (k, v) => { document.querySelector(`[data-sum="${k}"]`).textContent = v || '—'; };
    const unlock = (id, on) => document.getElementById(id).classList.toggle('is-locked', !on);
    let reqId = 0;

    function pickService(id, scroll = true) {
        const btn = $(`[data-service="${id}"]`);
        if (!btn) return;
        S.service = id; $('#fServiceId').value = id;
        $$('[data-service]').forEach(b => b.classList.toggle('on', b === btn));
        sum('service', btn.dataset.name); sum('price', btn.dataset.price);
        // فقط کسانی که این خدمت را انجام می‌دهند
        $$('[data-practitioner]').forEach(b => { const ok = b.dataset.practitioner === '0' || b.dataset.services.split(',').includes(String(id)); b.hidden = !ok; });
        if (S.practitioner && $(`[data-practitioner="${S.practitioner}"]`)?.hidden) S.practitioner = 0;
        unlock('stepPractitioner', true);
        pickPractitioner(S.practitioner, false);
        if (scroll) document.getElementById('stepPractitioner').scrollIntoView({ behavior: 'smooth', block: 'start' });
    }
    function pickPractitioner(id, scroll = true) {
        S.practitioner = id; $('#fPractitionerId').value = id;
        const btn = $(`[data-practitioner="${id}"]`);
        $$('[data-practitioner]').forEach(b => b.classList.toggle('on', b === btn));
        sum('practitioner', id ? btn?.dataset.name : T.any);
        resetTime(); unlock('stepTime', true); loadDays();
        if (scroll) document.getElementById('stepTime').scrollIntoView({ behavior: 'smooth', block: 'start' });
    }
    function resetTime() {
        S.minute = null; $('#fMinute').value = ''; sum('time', ''); unlock('stepContact', false); $('#bkSubmit').disabled = true;
    }
    async function loadDays() {
        const box = $('#bkDays'), my = ++reqId;
        box.innerHTML = `<span class="bk-muted">${T.load}</span>`; $('#bkSlots').innerHTML = '';
        try {
            const r = await fetch(`${form.dataset.daysUrl}&serviceId=${S.service}&practitionerId=${S.practitioner}`);
            const days = await r.json();
            if (my !== reqId) return;
            if (!days.some(d => d.date === S.date && d.count)) S.date = (days.find(d => d.count) || days[0]).date;
            box.innerHTML = days.map(d => `<button type="button" class="bk-day ${d.date === S.date ? 'on' : ''} ${d.closed || !d.count ? 'off' : ''}" data-date="${d.date}" data-full="${esc(d.full)}" ${d.closed || !d.count ? 'disabled' : ''}>
                <small>${esc(d.weekday)}</small><b>${esc(d.day)}</b><i>${esc(d.month)}</i><em>${d.closed ? T.closed : d.count ? `${fa(d.count)} ${T.slots}` : T.full}</em></button>`).join('');
            box.querySelectorAll('.bk-day').forEach(b => b.onclick = () => { S.date = b.dataset.date; box.querySelectorAll('.bk-day').forEach(x => x.classList.toggle('on', x === b)); resetTime(); loadSlots(); });
            box.querySelector('.bk-day.on')?.scrollIntoView({ inline: 'center', block: 'nearest' });
            loadSlots();
        } catch { box.innerHTML = `<span class="bk-muted">${T.err}</span>`; }
    }
    async function loadSlots() {
        const box = $('#bkSlots'), my = ++reqId;
        const day = $(`.bk-day[data-date="${S.date}"]`);
        sum('date', day?.dataset.full); $('#fDate').value = S.date;
        box.innerHTML = `<span class="bk-muted">${T.load}</span>`;
        try {
            const r = await fetch(`${form.dataset.slotsUrl}&serviceId=${S.service}&practitionerId=${S.practitioner}&date=${S.date}`);
            const slots = await r.json();
            if (my !== reqId) return;
            if (!slots.length) { box.innerHTML = `<p class="bk-muted">${T.none}</p>`; return; }
            const groups = [[T.morning, 0, 720], [T.afternoon, 720, 1020], [T.evening, 1020, 1440]];
            box.innerHTML = groups.map(([t, a, b]) => {
                const g = slots.filter(s => s.minute >= a && s.minute < b);
                return g.length ? `<div class="bk-slot-group"><h3>${t}</h3><div class="bk-slots">${g.map(s => `<button type="button" class="bk-slot" data-minute="${s.minute}" data-label="${esc(s.label)}" data-people="${s.practitioners.join(',')}">${esc(s.label)}</button>`).join('')}</div></div>` : '';
            }).join('');
            box.querySelectorAll('.bk-slot').forEach(b => b.onclick = () => {
                S.minute = +b.dataset.minute; $('#fMinute').value = S.minute;
                box.querySelectorAll('.bk-slot').forEach(x => x.classList.toggle('on', x === b));
                sum('time', b.dataset.label);
                if (!S.practitioner) { const ids = b.dataset.people.split(','); if (ids.length === 1) sum('practitioner', $(`[data-practitioner="${ids[0]}"]`)?.dataset.name); else sum('practitioner', T.any); }
                unlock('stepContact', true); $('#bkSubmit').disabled = false;
                document.getElementById('stepContact').scrollIntoView({ behavior: 'smooth', block: 'start' });
                setTimeout(() => $('#fullName').focus({ preventScroll: true }), 400);
            });
        } catch { box.innerHTML = `<span class="bk-muted">${T.err}</span>`; }
    }

    $$('[data-service]').forEach(b => b.onclick = () => pickService(+b.dataset.service));
    $$('[data-practitioner]').forEach(b => b.onclick = () => pickPractitioner(+b.dataset.practitioner));
    form.addEventListener('submit', e => {
        const latin = v => v.replace(/[۰-۹]/g, d => '۰۱۲۳۴۵۶۷۸۹'.indexOf(d)).replace(/[٠-٩]/g, d => '٠١٢٣٤٥٦٧٨٩'.indexOf(d));
        const need = [['#fullName', v => v.trim().length >= 2], ['#phone', v => latin(v).replace(/\D/g, '').length >= 10]];
        for (const [sel, ok] of need) { const el = $(sel); if (!ok(el.value)) { e.preventDefault(); el.focus(); el.classList.add('is-invalid'); return; } el.classList.remove('is-invalid'); }
        if (!$('[name="consent"]').checked) { e.preventDefault(); $('[name="consent"]').focus(); $('.bk-consent').classList.add('is-invalid'); return; }
        if (S.minute == null) { e.preventDefault(); return; }
        $('#bkSubmit').disabled = true;
    });

    if (S.service) pickService(S.service, false);
    else if ($$('[data-service]').length === 1) pickService(+$('[data-service]').dataset.service, false);
})();
