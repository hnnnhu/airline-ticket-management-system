const InventoryApp = {
    searchTimeout: null,

    init: function () {
        // Đóng Modal khi nhấn phím ESC
        $(document).on('keydown', function (e) {
            if (e.key === "Escape" && $('#ticketModalOverlay').hasClass('show')) {
                InventoryApp.closeModal();
            }
        });

        // ==========================================
        // SMART FILTER UX (DEBOUNCE & AUTO-SUBMIT)
        // ==========================================
        const $filterForm = $('#filterForm');

        // Gõ phím tìm kiếm: Đợi 400ms sau khi ngừng gõ mới Submit
        $('#searchInput').on('input', function () {
            clearTimeout(InventoryApp.searchTimeout);
            InventoryApp.searchTimeout = setTimeout(() => {
                $filterForm.submit();
            }, 400);
        });

        // Thay đổi Select, DatePicker: Submit ngay lập tức
        $filterForm.find('select, input[type="date"]').on('change', function () {
            $filterForm.submit();
        });
    },

    getCsrfToken: function () {
        // Bắt lấy chuỗi token tạo bởi @Html.AntiForgeryToken()
        return $('input[name="__RequestVerificationToken"]').val() || '';
    },

    openTicketDetail: function (ticketId) {
        Swal.fire({ title: 'Đang tải...', didOpen: () => { Swal.showLoading(); } });

        // Gọi khớp với Route [HttpGet("detail/{id}")] trong TicketInventoryController
        $.get(`/manager/ticket-inventory/detail/${ticketId}`)
            .done(function (res) {
                Swal.close();
                $('#ajaxModalContainer').html(res);
            })
            .fail(function (xhr) {
                Swal.fire('Lỗi', 'Không thể lấy thông tin chi tiết vé từ Server.', 'error');
            });
    },

    closeModal: function () {
        $('#ticketModalOverlay').removeClass('show');
        setTimeout(() => { $('#ajaxModalContainer').empty(); }, 300);
    },

    openAirlineDrawer: function (airlineId, event) {
        if (event) event.stopPropagation();

        // Gọi hàm của AirlineApp nếu tồn tại, ngược lại redirect trang
        if (typeof AirlineApp !== 'undefined') {
            InventoryApp.closeModal();
            AirlineApp.openDetailDrawer(airlineId);
        } else {
            window.location.href = `/manager/ticket-inventory/airlines?MaHangHangKhong=${airlineId}`;
        }
    },

    cancelTicket: function (ticketId, pnr, canCancel) {
        if (!canCancel) {
            Swal.fire('Không hợp lệ', 'Vé này đã vượt quá thời gian quy định hủy hoặc trạng thái không cho phép.', 'warning');
            return;
        }

        Swal.fire({
            title: `Xác nhận hủy vé ${pnr}?`,
            input: 'text',
            inputPlaceholder: 'Nhập lý do hủy vé (bắt buộc)...',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#d33',
            cancelButtonColor: '#6c757d',
            confirmButtonText: 'Tiến hành hủy',
            cancelButtonText: 'Đóng',
            inputValidator: (value) => {
                if (!value || value.trim() === '') return 'Bạn cần nhập lý do hủy!';
            }
        }).then((result) => {
            if (result.isConfirmed) {
                Swal.fire({ title: 'Đang xử lý...', allowOutsideClick: false, didOpen: () => { Swal.showLoading(); } });

                // Gọi khớp với Route [HttpPost("cancel-ticket/{id}")] trong TicketInventoryController
                $.ajax({
                    url: `/manager/ticket-inventory/cancel-ticket/${ticketId}`,
                    type: 'POST',
                    headers: { "RequestVerificationToken": this.getCsrfToken() },
                    data: { reason: result.value }
                })
                    .done(function (res) {
                        if (res.success) {
                            Swal.fire('Thành công!', res.message, 'success').then(() => location.reload());
                        } else {
                            Swal.fire('Lỗi', res.message, 'error');
                        }
                    })
                    .fail(function () {
                        Swal.fire('Lỗi', 'Lỗi kết nối tới máy chủ khi hủy vé.', 'error');
                    });
            }
        });
    }
};

$(document).ready(function () {
    InventoryApp.init();
});