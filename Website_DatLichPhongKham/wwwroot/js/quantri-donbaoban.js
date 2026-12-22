(function () {
    'use strict';

    function mo(modal) { modal.classList.remove('hidden'); }
    function dong(modal) { modal.classList.add('hidden'); }

    // Mỗi modal tự đóng bằng nút X, nút Hủy hoặc bấm nền tối (phần tử có data-close-dbb).
    document.querySelectorAll('#dbbApproveModal, #dbbRejectModal').forEach(function (modal) {
        modal.querySelectorAll('[data-close-dbb]').forEach(function (el) {
            el.addEventListener('click', function () { dong(modal); });
        });
    });

    document.addEventListener('keydown', function (e) {
        if (e.key !== 'Escape') return;
        document.querySelectorAll('#dbbApproveModal, #dbbRejectModal').forEach(function (modal) {
            if (!modal.classList.contains('hidden')) dong(modal);
        });
    });

    // ---- Duyệt: modal xác nhận (khóa khung và gửi email không hoàn tác được).
    var approveModal = document.getElementById('dbbApproveModal');
    if (approveModal) {
        var approveInfo = document.getElementById('dbbApproveInfo');
        var approveKhung = document.getElementById('dbbApproveKhung');
        var approveLich = document.getElementById('dbbApproveLich');
        var approveEmail = document.getElementById('dbbApproveEmail');
        var approveConfirm = document.getElementById('dbbApproveConfirm');
        var approveForm = null;

        document.querySelectorAll('.dbb-approve-form').forEach(function (form) {
            form.addEventListener('submit', function (e) {
                e.preventDefault();
                approveForm = form;

                var soLich = parseInt(form.dataset.lich, 10) || 0;
                approveInfo.textContent = 'Đơn #' + form.dataset.ma + ' \u00b7 ' + form.dataset.bacsi;
                approveKhung.textContent = form.dataset.khung;
                approveLich.textContent = soLich;
                approveLich.className = 'mt-1 font-headline-sm text-headline-sm font-bold ' +
                    (soLich > 0 ? 'text-error' : 'text-on-surface');
                approveEmail.textContent = soLich > 0
                    ? 'Các lịch đã xác nhận sẽ chuyển sang chờ đổi lịch và bệnh nhân nhận email đề xuất khung giờ mới.'
                    : 'Không có lịch đã xác nhận nào bị ảnh hưởng, sẽ không có email nào được gửi.';

                approveConfirm.disabled = false;
                approveConfirm.textContent = 'Xác nhận duyệt';
                mo(approveModal);
                approveConfirm.focus();
            });
        });

        approveConfirm.addEventListener('click', function () {
            if (!approveForm) return;
            approveConfirm.disabled = true;
            approveConfirm.textContent = 'Đang xử lý...';
            approveForm.submit(); // submit() không kích hoạt lại sự kiện submit nên không bị chặn lần nữa
        });
    }

    // ---- Từ chối: bắt buộc nhập lý do, điền vào input ẩn của form rồi gửi.
    var rejectModal = document.getElementById('dbbRejectModal');
    if (rejectModal) {
        var rejectInfo = document.getElementById('dbbRejectInfo');
        var reason = document.getElementById('dbbRejectReason');
        var error = document.getElementById('dbbRejectError');
        var rejectConfirm = document.getElementById('dbbRejectConfirm');
        var rejectForm = null;

        document.querySelectorAll('.dbb-reject').forEach(function (btn) {
            btn.addEventListener('click', function () {
                rejectForm = btn.closest('form');
                rejectInfo.textContent = 'Đơn #' + btn.dataset.ma + ' \u00b7 ' + btn.dataset.bacsi;
                reason.value = '';
                error.classList.add('hidden');
                rejectConfirm.disabled = false;
                mo(rejectModal);
                reason.focus();
            });
        });

        rejectConfirm.addEventListener('click', function () {
            var text = reason.value.trim();
            if (!text) { error.classList.remove('hidden'); return; }
            if (!rejectForm) return;
            rejectForm.querySelector('input[name="lyDoTuChoi"]').value = text;
            rejectConfirm.disabled = true;
            rejectForm.submit();
        });
    }
})();