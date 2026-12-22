// Giao diện quản trị: sidebar mobile, bộ lọc lịch, modal tạo ca làm việc.
(function () {
    'use strict';

    var $ = function (id) { return document.getElementById(id); };

    // ----- Sidebar trên màn hình nhỏ -----
    var sidebar = $('qtSidebar');
    var overlay = $('qtOverlay');
    function moSidebar(mo) {
        if (!sidebar || !overlay) return;
        sidebar.classList.toggle('-translate-x-full', !mo);
        overlay.classList.toggle('hidden', !mo);
    }
    if ($('qtMenuToggle')) $('qtMenuToggle').addEventListener('click', function () { moSidebar(true); });
    if ($('qtSidebarClose')) $('qtSidebarClose').addEventListener('click', function () { moSidebar(false); });
    if (overlay) overlay.addEventListener('click', function () { moSidebar(false); });

    // ----- Bộ lọc: đổi bác sĩ tải lại ngay, ô tìm kiếm tải lại khi dừng gõ / nhấn Enter -----
    var formLoc = $('formLoc');
    if (formLoc) {
        var locBacSi = $('locBacSi');
        if (locBacSi) locBacSi.addEventListener('change', function () { formLoc.submit(); });

        var oTim = formLoc.querySelector('input[name="q"]');
        if (oTim) {
            var timer = null;
            var giaTriCu = oTim.value;
            oTim.addEventListener('input', function () {
                clearTimeout(timer);
                timer = setTimeout(function () {
                    if (oTim.value !== giaTriCu) formLoc.submit();
                }, 600);
            });
            // Giữ con trỏ ở cuối ô tìm kiếm sau khi tải lại
            if (giaTriCu) { oTim.focus(); oTim.setSelectionRange(giaTriCu.length, giaTriCu.length); }
        }
    }

    // ----- Modal tạo ca -----
    var modal = $('createShiftModal');
    var form = $('formTaoCa');
    if (!modal || !form) return;

    var hopLoi = $('taoCaLoi');
    var btnLuu = $('btnSubmitCa');
    var toast = $('qtToast');

    function hienLoi(danhSach) {
        hopLoi.innerHTML = '';
        danhSach.forEach(function (msg) {
            var d = document.createElement('div');
            d.textContent = msg; // textContent: tránh chèn HTML
            hopLoi.appendChild(d);
        });
        hopLoi.classList.remove('hidden');
    }
    function xoaLoi() { hopLoi.classList.add('hidden'); hopLoi.innerHTML = ''; }

    function hienToast(msg) {
        toast.textContent = msg;
        toast.classList.remove('hidden');
    }

    function layThoiGianVn() {
        var now = new Date();
        var vn = new Date(now.getTime() + (now.getTimezoneOffset() + 420) * 60000);
        var yyyy = vn.getFullYear();
        var mm = String(vn.getMonth() + 1).padStart(2, '0');
        var dd = String(vn.getDate()).padStart(2, '0');
        return {
            ngay: yyyy + '-' + mm + '-' + dd,
            phut: vn.getHours() * 60 + vn.getMinutes()
        };
    }

    function congMotNgay(yyyyMmDd) {
        var p = yyyyMmDd.split('-').map(Number);
        var d = new Date(Date.UTC(p[0], p[1] - 1, p[2] + 1));
        return d.toISOString().slice(0, 10);
    }

    function moModal() {
        xoaLoi();
        var vn = layThoiGianVn();
        if (vn.phut >= 17 * 60 + 1) {
            var ngayMai = congMotNgay(vn.ngay);
            form.NgayLam.min = ngayMai;
            if (!form.NgayLam.value || form.NgayLam.value <= vn.ngay) {
                form.NgayLam.value = ngayMai;
            }
        }
        modal.classList.remove('hidden');
    }
    function dongModal() { modal.classList.add('hidden'); }

    $('btnOpenCreateShift').addEventListener('click', moModal);
    $('btnCloseModal').addEventListener('click', dongModal);
    $('btnCancelModal').addEventListener('click', dongModal);
    modal.addEventListener('click', function (e) { if (e.target === modal) dongModal(); });
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && !modal.classList.contains('hidden')) dongModal();
    });

    // Đổi Sáng/Chiều thì gợi ý giờ mặc định (vẫn sửa được)
    Array.prototype.forEach.call(form.querySelectorAll('input[name="LoaiCa"]'), function (radio) {
        radio.addEventListener('change', function () {
            var ds = modal.dataset;
            if (radio.value === 'Sang') {
                form.GioBatDau.value = ds.sangBd; form.GioKetThuc.value = ds.sangKt;
            } else {
                form.GioBatDau.value = ds.chieuBd; form.GioKetThuc.value = ds.chieuKt;
            }
        });
    });

    function phut(hhmm) {
        var p = hhmm.split(':');
        return parseInt(p[0], 10) * 60 + parseInt(p[1], 10);
    }

    // Kiểm tra phía client (server vẫn kiểm tra lại toàn bộ)
    function kiemTra() {
        var loi = [];
        var vn = layThoiGianVn();

        if (!form.MaBacSi.value) loi.push('Vui lòng chọn bác sĩ.');
        if (!form.NgayLam.value) {
            loi.push('Vui lòng chọn ngày làm việc.');
        } else if (form.NgayLam.value < vn.ngay) {
            loi.push('Không thể tạo ca cho ngày trong quá khứ.');
        } else if (form.NgayLam.value === vn.ngay && vn.phut >= 17 * 60 + 30) {
            loi.push('Đã qua giờ làm việc hôm nay (17:30), vui lòng chọn từ ngày hôm sau.');
        }

        if (!form.GioBatDau.value) loi.push('Vui lòng nhập giờ bắt đầu.');
        if (!form.GioKetThuc.value) loi.push('Vui lòng nhập giờ kết thúc.');
        if (form.GioBatDau.value && form.GioKetThuc.value) {
            var bd = phut(form.GioBatDau.value), kt = phut(form.GioKetThuc.value);
            if (form.NgayLam.value === vn.ngay && vn.phut < 17 * 60 + 30 && bd <= vn.phut) {
                loi.push('Không thể tạo ca làm việc trước thời gian hiện tại.');
            } else if (kt <= bd) {
                loi.push('Giờ kết thúc phải lớn hơn giờ bắt đầu.');
            } else if (kt - bd < 30) {
                loi.push('Ca làm việc phải dài ít nhất 30 phút.');
            }
        }
        return loi;
    }

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        xoaLoi();

        var loi = kiemTra();
        if (loi.length) { hienLoi(loi); return; }

        btnLuu.disabled = true; // chặn bấm lưu nhiều lần
        fetch(form.action, {
            method: 'POST',
            body: new FormData(form), // gồm __RequestVerificationToken
            headers: { 'X-Requested-With': 'XMLHttpRequest' },
            credentials: 'same-origin'
        })
            .then(function (res) {
                return res.json().then(function (data) { return data; });
            })
            .then(function (data) {
                if (data.ok) {
                    dongModal();
                    hienToast(data.message);
                    setTimeout(function () { window.location.href = data.redirectUrl; }, 900);
                } else {
                    hienLoi(data.errors && data.errors.length ? data.errors : [data.message]);
                    btnLuu.disabled = false;
                }
            })
            .catch(function () {
                hienLoi(['Không thể lưu. Phiên đăng nhập có thể đã hết hạn hoặc hệ thống gặp lỗi, vui lòng tải lại trang.']);
                btnLuu.disabled = false;
            });
    });
})();
