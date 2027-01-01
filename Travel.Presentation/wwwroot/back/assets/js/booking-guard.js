// Two safety nets for the booking form (Create and Edit), loaded after booking-form.js:
//   1. before saving, ask if a booking with the same traveller on the same dates already exists;
//   2. before leaving, warn that what was typed hasn't been saved.
// Both listen for "submit" on window, which runs after every listener on the form, so a save the form
// itself refused (defaultPrevented) is ignored.
(function () {
    'use strict';

    var form = document.getElementById('booking-form') || document.getElementById('booking-edit-form');
    if (!form) return;
    var isCreate = form.id === 'booking-form';

    // ---- 1. entered twice? ---------------------------------------------------------------------
    function names() {
        return Array.prototype.map.call(form.querySelectorAll('.guest-name'), function (i) { return i.value.trim(); })
            .filter(Boolean);
    }
    function date(id) { var el = document.getElementById(id); return el ? el.value : ''; }
    function signature() { return names().sort().join('|') + '#' + date('arrivalDate') + '#' + date('departureDate'); }

    // An existing booking is only asked about again when its names or dates change.
    var answered = isCreate ? null : signature();
    var asking = false;

    function ask(matches) {
        var box = document.createElement('div');
        var intro = document.createElement('p');
        intro.textContent = 'The same traveller is already booked on overlapping dates:';
        box.appendChild(intro);
        matches.forEach(function (m) {
            var line = document.createElement('p');
            line.className = 'mb-1';
            var link = document.createElement('a');
            link.href = m.url;
            link.target = '_blank';
            link.rel = 'noopener';
            link.textContent = m.code;
            line.appendChild(link);
            line.appendChild(document.createTextNode(' · ' + m.guest + ' · ' + m.dates));
            box.appendChild(line);
        });
        return Swal.fire({
            title: 'Entered twice?', html: box, icon: 'warning', showCancelButton: true,
            confirmButtonText: 'Save anyway', cancelButtonText: 'Go back',
            confirmButtonColor: '#f1b44c', cancelButtonColor: '#74788d'
        }).then(function (r) { return r.isConfirmed; });
    }

    window.addEventListener('submit', function (e) {
        if (e.target !== form || e.defaultPrevented) return;
        if (asking) { e.preventDefault(); return; }
        var now = signature();
        if (now === answered || !names().length) return;

        e.preventDefault();
        asking = true;
        var pressed = e.submitter;
        var body = new FormData();
        var token = form.querySelector('[name="__RequestVerificationToken"]');
        var id = form.querySelector('[name="Id"]');
        body.append('__RequestVerificationToken', token ? token.value : '');
        body.append('id', id ? id.value : '0');
        body.append('arrivalDate', date('arrivalDate'));
        body.append('departureDate', date('departureDate'));
        names().forEach(function (n) { body.append('names', n); });

        // A click, not requestSubmit(): jquery-validate notes "Save as unfinished" on the click.
        function save() {
            asking = false;
            answered = now;
            if (pressed) pressed.click(); else form.requestSubmit();
        }

        fetch('/Booking/SimilarBookings', { method: 'POST', body: body, headers: { 'X-Requested-With': 'XMLHttpRequest' } })
            .then(function (r) { return r.json(); })
            .then(function (data) {
                if (!data.matches || !data.matches.length) { save(); return; }
                return ask(data.matches).then(function (yes) { if (yes) save(); else asking = false; });
            })
            // The check is a courtesy: if it can't be made, the save goes ahead.
            .catch(save);
    });

    // ---- 2. leaving with unsaved typing ----------------------------------------------------------
    function snapshot() {
        var parts = [];
        new FormData(form).forEach(function (value, key) {
            if (key === '__RequestVerificationToken') return;
            parts.push(key + '=' + (value instanceof File ? value.name + ':' + value.size : value));
        });
        return parts.join('\n');
    }

    var clean = null;   // the form as it was before the first touch
    var saving = false;
    // A page the server sent back with errors already holds typing that isn't saved.
    var panel = document.getElementById('form-errors');
    var returned = !!panel && !panel.classList.contains('d-none');

    ['pointerdown', 'keydown', 'focusin', 'dragenter'].forEach(function (type) {
        form.addEventListener(type, function () { if (clean === null) clean = snapshot(); }, true);
    });
    window.addEventListener('submit', function (e) {
        if (e.target === form && !e.defaultPrevented) saving = true;
    });
    window.addEventListener('pageshow', function () { saving = false; });
    window.addEventListener('beforeunload', function (e) {
        if (saving) return;
        if (!returned && (clean === null || snapshot() === clean)) return;
        e.preventDefault();
        e.returnValue = '';
    });
})();
