// Trang danh sách dịch vụ: tìm kiếm + sắp xếp theo chi phí ngay trên trình duyệt.
// Lọc theo loại do server xử lý (DichVuController.Index?loai=...), file này không đụng tới.
(function () {
    'use strict';

    var grid = document.getElementById('clinicServiceGrid');
    if (!grid) {
        return; // không có dịch vụ nào để tìm/sắp xếp
    }

    var searchInput = document.getElementById('clinicServiceSearch');
    var sortSelect = document.getElementById('clinicServiceSort');
    var counter = document.getElementById('clinicServiceCount');
    var noResult = document.getElementById('clinicServiceNoResult');
    var cards = Array.prototype.slice.call(grid.querySelectorAll('.clinic-service-card'));

    // Bỏ dấu tiếng Việt để gõ "mun" vẫn tìm ra "mụn"
    function normalize(text) {
        return (text || '')
            .toLowerCase()
            .normalize('NFD')
            .replace(/[\u0300-\u036f]/g, '')
            .replace(/đ/g, 'd')
            .trim();
    }

    function applySearch() {
        var term = normalize(searchInput ? searchInput.value : '');
        var visible = 0;

        cards.forEach(function (card) {
            var haystack = normalize(card.getAttribute('data-name') + ' ' + card.getAttribute('data-desc'));
            var match = term === '' || haystack.indexOf(term) !== -1;
            card.hidden = !match;
            if (match) {
                visible++;
            }
        });

        if (counter) {
            counter.textContent = visible;
        }
        if (noResult) {
            noResult.hidden = visible !== 0;
        }
    }

    function applySort() {
        var order = sortSelect ? sortSelect.value : 'default';

        var sorted = cards.slice().sort(function (a, b) {
            var priceA = parseInt(a.getAttribute('data-price'), 10) || 0;
            var priceB = parseInt(b.getAttribute('data-price'), 10) || 0;

            if (order === 'price-asc') { return priceA - priceB; }
            if (order === 'price-desc') { return priceB - priceA; }
            return parseInt(a.getAttribute('data-index'), 10) - parseInt(b.getAttribute('data-index'), 10);
        });

        sorted.forEach(function (card) {
            grid.appendChild(card);
        });
    }

    if (searchInput) {
        searchInput.addEventListener('input', applySearch);
    }
    if (sortSelect) {
        sortSelect.addEventListener('change', applySort);
    }
})();
