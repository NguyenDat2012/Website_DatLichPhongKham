(function () {
    var root = document.getElementById('clinicPatientRoot');
    if (!root) { return; }

    // Tab
    var tabs = root.querySelectorAll('.clinic-patient-tab');
    var panes = {
        upcoming: document.getElementById('clinicPatientPaneUpcoming'),
        history: document.getElementById('clinicPatientPaneHistory')
    };
    tabs.forEach(function (tab) {
        tab.addEventListener('click', function () {
            var name = tab.getAttribute('data-tab');
            tabs.forEach(function (t) {
                var on = t === tab;
                t.classList.toggle('is-active', on);
                t.setAttribute('aria-selected', on ? 'true' : 'false');
            });
            Object.keys(panes).forEach(function (k) {
                panes[k].classList.toggle('is-active', k === name);
                panes[k].hidden = k !== name;
            });
        });
    });

    // Modal
    var openEl = null;
    var editModal = document.getElementById('clinicPatientEditModal');

    function resetEditModal() {
        if (!editModal) { return; }
        var form = editModal.querySelector('form');
        if (!form) { return; }

        // 1. Trả toàn bộ input về giá trị gốc từ DB & gỡ viền đỏ
        form.querySelectorAll('input[data-original]').forEach(function (input) {
            var orig = input.getAttribute('data-original') || '';
            input.value = orig;
            input.defaultValue = orig;
            input.classList.remove('input-validation-error');
            input.removeAttribute('aria-invalid');
        });

        // 2. Xóa thông báo lỗi của từng trường
        form.querySelectorAll('.clinic-patient-field-error').forEach(function (span) {
            span.textContent = '';
            span.classList.remove('field-validation-error');
            span.classList.add('field-validation-valid');
        });

        // 3. Xóa lỗi tổng (asp-validation-summary) nếu có
        var summary = form.querySelector('.clinic-patient-modal-error');
        if (summary) {
            summary.innerHTML = '';
            summary.classList.remove('validation-summary-errors');
            summary.classList.add('validation-summary-valid');
        }
    }

    function openModal(el) { openEl = el; el.hidden = false; }
    function closeModal() {
        if (openEl) {
            var closing = openEl;
            closing.hidden = true;
            openEl = null;
            if (closing === editModal) { resetEditModal(); }
        }
    }

    root.querySelectorAll('#clinicPatientEditModal, #clinicPatientCancelModal').forEach(function (overlay) {
        overlay.addEventListener('click', function (e) {
            if (e.target === overlay || e.target.closest('[data-close]')) { closeModal(); }
        });
    });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape') { closeModal(); } });

    // Trang vẽ lại kèm lỗi: modal sửa hồ sơ đã mở sẵn
    if (editModal && !editModal.hidden) { openEl = editModal; }

    document.getElementById('clinicPatientEditBtn').addEventListener('click', function () {
        openModal(editModal);
    });

    root.querySelectorAll('[data-action="cancel"]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            var card = btn.closest('.clinic-patient-card');
            var id = card.getAttribute('data-id');
            document.getElementById('clinicPatientCancelId').value = id;
            document.getElementById('clinicPatientCancelCode').textContent = '#' + id;
            document.getElementById('clinicPatientCancelService').textContent = card.getAttribute('data-service');
            document.getElementById('clinicPatientCancelDoctor').textContent = card.getAttribute('data-doctor');
            document.getElementById('clinicPatientCancelTime').textContent = card.getAttribute('data-label');
            document.getElementById('cpLyDoHuy').selectedIndex = 0;
            openModal(document.getElementById('clinicPatientCancelModal'));
        });
    });

    // Chọn bác sĩ hoặc ngày xong tự tải khung giờ (form GET); không có JS thì dùng nút trong <noscript>
    root.querySelectorAll('[data-auto-submit]').forEach(function (input) {
        input.addEventListener('change', function () { input.form.submit(); });
    });

    // Chống bấm gửi nhiều lần
    root.querySelectorAll('form[method="post"]').forEach(function (form) {
        form.addEventListener('submit', function () {
            form.querySelectorAll('button[type="submit"]').forEach(function (b) { b.disabled = true; });
        });
    });

    // Toast tự ẩn
    var toast = document.getElementById('clinicPatientToast');
    if (toast) { setTimeout(function () { toast.hidden = true; }, 4000); }
})();