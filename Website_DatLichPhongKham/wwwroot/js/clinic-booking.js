(function () {
    'use strict';

    var root = document.getElementById('clinicBookingRoot');
    if (!root) {
        return;
    }

    var urlLich = root.getAttribute('data-url-lich');   // /LichHen/DatLich
    var maDichVu = root.getAttribute('data-ma-dichvu');

    var form = document.getElementById('clinicBookingForm');
    var scheduleEl = document.getElementById('bookingSchedule');   // vùng "Chọn Ngày & Giờ Khám"
    var maKhungInput = document.getElementById('MaKhungGio');
    var maBacSiInput = document.getElementById('MaBacSi');
    var timeEl = document.getElementById('bookingSummaryTime');
    var formError = document.getElementById('bookingFormError');
    var formErrorText = document.getElementById('bookingFormErrorText');
    var doctorImg = document.getElementById('bookingDoctorImg');
    var doctorNameEls = document.querySelectorAll('[data-bind="tenBacSi"]');
    var overlay = document.getElementById('bookingDoctorOverlay');
    var modal = document.getElementById('bookingDoctorModal');
    var doctorList = document.getElementById('bookingDoctorList');

    var slotLabel = '';   // giờ đang chọn, ví dụ "08:30"

    // ---------- Hiển thị ----------

    // Ngày đang chọn nằm trong input ẩn "Ngay" của vùng lịch (server render)
    function getHiddenValue(name) {
        var input = scheduleEl.querySelector('input[name="' + name + '"]');
        return input ? input.value : '';
    }

    function formatDateVi(isoDate, timeLabel) {
        if (!isoDate) {
            return 'Chưa chọn';
        }
        var parts = isoDate.split('-');
        var date = new Date(Number(parts[0]), Number(parts[1]) - 1, Number(parts[2]));
        var weekday = date.toLocaleDateString('vi-VN', { weekday: 'long' });
        var weekdayText = weekday.charAt(0).toUpperCase() + weekday.slice(1);
        var dateText = parts[2] + '/' + parts[1] + '/' + parts[0];
        return timeLabel
            ? timeLabel + ' - ' + weekdayText + ', ' + dateText
            : weekdayText + ', ' + dateText;
    }

    function updateSummaryTime() {
        if (timeEl) {
            timeEl.textContent = formatDateVi(getHiddenValue('Ngay'), slotLabel);
        }
    }

    function clearSlot() {
        slotLabel = '';
        maKhungInput.value = '';
        updateSummaryTime();
    }

    function showError(message) {
        if (!formError) {
            return;
        }
        if (formErrorText) {
            formErrorText.textContent = message || '';
        } else {
            formError.textContent = message || '';
        }
        formError.hidden = !message;
        if (message) {
            formError.scrollIntoView({ behavior: 'smooth', block: 'center' });
        }
    }

    // ---------- Đổi ngày / đổi tuần / đổi bác sĩ: xin server HTML của vùng lịch ----------

    function loadSchedule(tuanBatDau, ngay) {
        var params = new URLSearchParams({
            maDichVu: maDichVu,
            maBacSi: maBacSiInput.value,
            tuanBatDau: tuanBatDau,
            ngay: ngay
        });

        fetch(urlLich + '?' + params.toString(), { headers: { 'X-Requested-With': 'XMLHttpRequest' } })
            .then(function (res) {
                if (!res.ok) {
                    throw new Error('load failed');
                }
                return res.text();
            })
            .then(function (html) {
                scheduleEl.innerHTML = html;
                showError('');
                clearSlot();
            })
            .catch(function () {
                showError('Không tải được lịch khám. Vui lòng thử lại.');
            });
    }

    scheduleEl.addEventListener('click', function (e) {
        // Bấm ngày hoặc nút tuần trước/sau (mang sẵn data-tuan và data-ngay do server tính)
        var navBtn = e.target.closest('[data-tuan]');
        if (navBtn && !navBtn.disabled) {
            loadSchedule(navBtn.getAttribute('data-tuan'), navBtn.getAttribute('data-ngay'));
            return;
        }

        // Bấm chọn khung giờ
        var slotBtn = e.target.closest('.clinic-booking-slot');
        if (slotBtn && !slotBtn.disabled) {
            maKhungInput.value = slotBtn.getAttribute('data-id');
            slotLabel = slotBtn.getAttribute('data-label');
            scheduleEl.querySelectorAll('.clinic-booking-slot').forEach(function (el) {
                el.classList.remove('is-selected');
            });
            slotBtn.classList.add('is-selected');
            showError('');
            updateSummaryTime();
        }
    });

    // ---------- Chọn bác sĩ khác (danh sách đã được server render sẵn) ----------

    function openModal() {
        overlay.classList.add('is-open');
        modal.classList.add('is-open');
    }

    function closeModal() {
        overlay.classList.remove('is-open');
        modal.classList.remove('is-open');
    }

    doctorList.addEventListener('click', function (e) {
        var btn = e.target.closest('.clinic-booking-doctor-btn');
        if (!btn) {
            return;
        }

        maBacSiInput.value = btn.getAttribute('data-ma-bacsi');
        var name = (btn.getAttribute('data-hoc-vi') + ' ' + btn.getAttribute('data-ten')).trim();
        doctorNameEls.forEach(function (el) {
            el.textContent = name;
        });
        if (doctorImg) {
            doctorImg.src = btn.getAttribute('data-anh');
        }

        doctorList.querySelectorAll('.clinic-booking-doctor-btn').forEach(function (el) {
            el.classList.remove('is-selected');
        });
        btn.classList.add('is-selected');

        closeModal();
        loadSchedule(getHiddenValue('TuanBatDau'), getHiddenValue('Ngay'));
    });

    document.getElementById('bookingChangeDoctor').addEventListener('click', openModal);
    document.getElementById('bookingCloseDoctorModal').addEventListener('click', closeModal);
    overlay.addEventListener('click', closeModal);

    // ---------- Gửi form: submit bình thường, server xử lý ----------

    form.addEventListener('submit', function (e) {
        if (!maKhungInput.value) {
            e.preventDefault();
            showError('Vui lòng chọn khung giờ khám.');
            return;
        }
        document.getElementById('bookingSubmitBtn').disabled = true;
    });

    // Bấm Back về trang này thì mở khóa lại nút Xác nhận
    window.addEventListener('pageshow', function () {
        document.getElementById('bookingSubmitBtn').disabled = false;
    });

    updateSummaryTime();
})();