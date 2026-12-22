(function () {
    var form = document.getElementById("formLocLichHen");
    var inputQ = document.getElementById("qLichHen");
    var inputNgay = document.getElementById("ngayLichHen");
    var ngayHidden = document.getElementById("ngayHidden");
    var timer = null;

    if (form && inputQ) {
        inputQ.addEventListener("input", function () {
            clearTimeout(timer);
            timer = setTimeout(function () { form.submit(); }, 400);
        });
    }

    if (form && inputNgay && ngayHidden) {
        inputNgay.addEventListener("change", function () {
            if (inputNgay.value) {
                ngayHidden.value = inputNgay.value;
                form.submit();
            }
        });
    }

    //Modal check-in
    var modalCheckIn = document.getElementById("modalCheckIn");
    var modalCheckInText = document.getElementById("modalCheckInText");
    var btnXacNhanCheckIn = document.getElementById("btnXacNhanCheckIn");
    var formCheckInDangChon = null;

    function dongModalCheckIn() {
        if (modalCheckIn) {
            modalCheckIn.classList.add("hidden");
        }
        formCheckInDangChon = null;
    }

    document.querySelectorAll("[data-close-checkin]").forEach(function (btn) {
        btn.addEventListener("click", dongModalCheckIn);
    });

    if (btnXacNhanCheckIn) {
        btnXacNhanCheckIn.addEventListener("click", function () {
            if (formCheckInDangChon) {
                formCheckInDangChon.submit();
            }
        });
    }

    document.querySelectorAll(".js-checkin").forEach(function (el) {
        el.addEventListener("submit", function (e) {
            e.preventDefault();
            var name = el.getAttribute("data-name") || "bệnh nhân";
            var code = el.getAttribute("data-code") || "";
            formCheckInDangChon = el;
            if (modalCheckInText) {
                modalCheckInText.textContent = "Xác nhận check-in ngay cho " + name + " (mã #" + code + ")?";
            }
            if (modalCheckIn) {
                modalCheckIn.classList.remove("hidden");
            }
        });
    });

    //Modal xem đề xuất
    var modal = document.getElementById("modalDeXuat");
    var body = document.getElementById("modalDeXuatBody");
    var maEl = document.getElementById("modalDeXuatMa");

    function dongModal() {
        if (modal) {
            modal.classList.add("hidden");
        }
    }

    document.querySelectorAll("[data-close-dexuat]").forEach(function (btn) {
        btn.addEventListener("click", dongModal);
    });

    document.querySelectorAll(".js-xem-dexuat").forEach(function (btn) {
        btn.addEventListener("click", function () {
            var id = btn.getAttribute("data-id");
            if (!id || !modal || !body) {
                return;
            }

            maEl.textContent = "Mã lịch hẹn #" + id;
            body.innerHTML = "<p class=\"text-outline\">Đang tải...</p>";
            modal.classList.remove("hidden");

            fetch("/QuanTri/ChiTietDeXuat?maLichHen=" + encodeURIComponent(id), {
                headers: { "Accept": "application/json" }
            })
                .then(function (res) { return res.json(); })
                .then(function (data) {
                    if (!data.ok) {
                        body.innerHTML = "<p class=\"text-error\">" + (data.message || "Không tải được đề xuất.") + "</p>";
                        return;
                    }

                    if (!data.items || data.items.length === 0) {
                        body.innerHTML = "<p class=\"text-outline\">Chưa có thông tin đề xuất.</p>";
                        return;
                    }

                    body.innerHTML = data.items.map(function (item) {
                        return '<div class="p-3 rounded-xl bg-surface-container-low">' +
                            "<p class=\"font-label-lg text-label-lg font-bold\">" + item.ngayMoi + " · " + item.gioMoi + "</p>" +
                            "<p class=\"font-body-sm text-body-sm text-on-surface\">Bác sĩ: " + item.bacSiMoi + "</p>" +
                            "<p class=\"font-body-sm text-body-sm text-outline\">Hạn phản hồi: " + item.hetHan + "</p>" +
                            "<p class=\"font-label-md text-label-md font-semibold mt-1\">" + item.nhanTrangThai + "</p>" +
                            "</div>";
                    }).join("");
                })
                .catch(function () {
                    body.innerHTML = "<p class=\"text-error\">Không tải được đề xuất.</p>";
                });
        });
    });
})();
