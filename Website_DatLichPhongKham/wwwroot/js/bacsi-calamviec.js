(function () {
    'use strict';

    var modal = document.getElementById('bbModal');
    if (!modal) return;

    var form = document.getElementById('bbForm');
    var ngay = document.getElementById('bbNgay');
    var gioA = document.getElementById('bbGioA');
    var gioB = document.getElementById('bbGioB');
    var loi = document.getElementById('bbError');
    var submit = document.getElementById('bbSubmit');

    function mo(n, a, b) {
        ngay.value = n || '';
        gioA.value = a || '';
        gioB.value = b || '';
        form.querySelector('textarea').value = '';
        loi.classList.add('hidden');
        modal.classList.remove('hidden');
        (a ? form.querySelector('textarea') : gioA).focus();
    }

    function dong() { modal.classList.add('hidden'); }

    var nutChinh = document.getElementById('bbOpen');
    if (nutChinh) {
        nutChinh.addEventListener('click', function () { mo(nutChinh.dataset.ngay, '', ''); });
    }

    document.querySelectorAll('.bb-open-ca').forEach(function (btn) {
        btn.addEventListener('click', function () { mo(btn.dataset.ngay, btn.dataset.gioA, btn.dataset.gioB); });
    });

    modal.querySelectorAll('[data-close-bb]').forEach(function (el) { el.addEventListener('click', dong); });
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && !modal.classList.contains('hidden')) dong();
    });

    form.addEventListener('submit', function (e) {
        if (gioA.value && gioB.value && gioB.value <= gioA.value) {
            e.preventDefault();
            loi.textContent = 'Giờ kết thúc phải sau giờ bắt đầu.';
            loi.classList.remove('hidden');
            return;
        }
        submit.disabled = true;
        submit.textContent = 'Đang gửi...';
    });

    document.querySelectorAll('.bb-cancel-form').forEach(function (f) {
        f.addEventListener('submit', function (e) {
            if (!window.confirm('Hủy đơn báo bận #' + f.dataset.ma + '?')) e.preventDefault();
        });
    });
})();
