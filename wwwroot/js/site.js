// ===== Funkcje działające na każdej stronie =====
document.addEventListener('DOMContentLoaded', function () {

    // 1. Zielone komunikaty znikają same po 4 sekundach
    document.querySelectorAll('.alert.auto-hide').forEach(function (alert) {
        setTimeout(function () {
            bootstrap.Alert.getOrCreateInstance(alert).close();
        }, 4000);
    });

    // 2. Licznik znaków pod każdym polem tekstowym z limitem (maxlength)
    document.querySelectorAll('textarea[maxlength]').forEach(function (textarea) {
        const counter = document.createElement('div');
        counter.className = 'form-text text-end';
        textarea.insertAdjacentElement('afterend', counter);

        function update() {
            const max = textarea.getAttribute('maxlength');
            const length = textarea.value.length;
            counter.textContent = length + ' / ' + max;
            counter.classList.toggle('text-danger', length > max * 0.9); // czerwony blisko limitu
        }

        textarea.addEventListener('input', update);
        update();
    });
});