(function () {
    'use strict';

    var form = document.getElementById('doctorAppointmentFilter');
    var inputQ = document.getElementById('doctorAppointmentSearch');
    var inputNgay = document.getElementById('doctorAppointmentDate');
    var ngayHidden = document.getElementById('doctorAppointmentDateValue');

    if (form && inputQ) {
        var timer = null;
        var giaTriCu = inputQ.value;
        inputQ.addEventListener('input', function () {
            clearTimeout(timer);
            timer = setTimeout(function () {
                if (inputQ.value !== giaTriCu) form.submit();
            }, 500);
        });
        if (giaTriCu) { inputQ.focus(); inputQ.setSelectionRange(giaTriCu.length, giaTriCu.length); }
    }

    if (form && inputNgay && ngayHidden) {
        inputNgay.addEventListener('change', function () {
            if (inputNgay.value) {
                ngayHidden.value = inputNgay.value;
                form.submit();
            }
        });
    }

    // ----- Modal xác nhận trước khi cập nhật "Đã khám" -----
    var modalDone = document.getElementById('doctorAppointmentDoneModal');
    var textDone = document.getElementById('doctorAppointmentDoneText');
    var btnConfirmDone = document.getElementById('btnConfirmDoctorDone');
    var formDoneDangChon = null;

    function dongModalDone() {
        if (modalDone) modalDone.classList.add('hidden');
        document.body.classList.remove('overflow-hidden');
        formDoneDangChon = null;
    }

    document.querySelectorAll('[data-close-doctor-done]').forEach(function (el) {
        el.addEventListener('click', dongModalDone);
    });

    if (btnConfirmDone) {
        btnConfirmDone.addEventListener('click', function () {
            if (formDoneDangChon) {
                formDoneDangChon.submit();
            }
        });
    }

    document.querySelectorAll('.doctor-appointment-done-form').forEach(function (f) {
        f.addEventListener('submit', function (e) {
            e.preventDefault();
            var ten = f.getAttribute('data-name') || 'bệnh nhân';
            var ma = f.getAttribute('data-code') || '';
            formDoneDangChon = f;
            if (textDone) {
                textDone.textContent = 'Cập nhật lịch hẹn #' + ma + ' của ' + ten + ' là ĐÃ KHÁM?';
            }
            if (modalDone) {
                modalDone.classList.remove('hidden');
                document.body.classList.add('overflow-hidden');
            }
        });
    });

    // ----- Modal chi tiết -----
    var modal = document.getElementById('doctorAppointmentModal');

    function dat(id, text) {
        var el = document.getElementById(id);
        if (el) el.textContent = text;
    }

    function mo(btn) {
        if (!modal) return;
        var d = btn.dataset;
        dat('dam-ten', d.ten);
        dat('dam-tuoi', d.tuoi);
        dat('dam-gt', d.gt);
        dat('dam-sdt', d.sdt);
        dat('dam-dv', d.dv);
        dat('dam-ngay', d.ngay);
        dat('dam-gio', d.gio);
        dat('dam-nhan', d.nhan);
        dat('dam-ma', '#' + d.ma);
        dat('dam-mota', d.mota);
        modal.classList.remove('hidden');
        document.body.classList.add('overflow-hidden');
    }

    function dong() {
        if (modal) modal.classList.add('hidden');
        document.body.classList.remove('overflow-hidden');
    }

    document.querySelectorAll('.doctor-appointment-detail-btn').forEach(function (btn) {
        btn.addEventListener('click', function () { mo(btn); });
    });
    document.querySelectorAll('[data-close-doctor-appointment]').forEach(function (el) {
        el.addEventListener('click', dong);
    });
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') {
            dong();
            dongModalDone();
        }
    });
})();