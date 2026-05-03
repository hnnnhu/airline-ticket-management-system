const AirlineApp = {
    init: function () {
        // Đóng drawer khi nhấn ESC
        $(document).on('keydown', function (e) {
            if (e.key === "Escape" && $('.drawer-panel').hasClass('active')) {
                AirlineApp.closeDrawer();
            }
        });

        // Gắn sự kiện filter tự động reload khi thay đổi trạng thái
        $('#filterForm select').on('change', function () {
            $('#filterForm').submit();
        });
    },

    getCsrfToken: function () {
        return $('input[name="__RequestVerificationToken"]').val();
    },

    // ==========================================
    // 1. DRAWER & TABS LOGIC
    // ==========================================
    openDetailDrawer: function (id) {
        Swal.fire({
            title: 'Đang tải...',
            allowOutsideClick: false,
            didOpen: () => { Swal.showLoading(); }
        });

        $.get(`/manager/ticket-inventory/airline-detail/${id}`)
            .done(function (res) {
                Swal.close();
                $('#ajaxDrawerContainer').html(res);
                AirlineApp.initTabs();
                // Kích hoạt hiệu ứng hiển thị
                $('.drawer-panel').addClass('active');
                $('.drawer-overlay').addClass('active');
            })
            .fail(function () {
                Swal.fire('Lỗi', 'Không thể tải dữ liệu hãng bay từ máy chủ.', 'error');
            });
    },

    closeDrawer: function () {
        $('.drawer-panel').removeClass('active');
        $('.drawer-overlay').removeClass('active');
        // Xóa nội dung sau khi hiệu ứng trượt kết thúc để tránh trùng lặp ID
        setTimeout(() => { $('#ajaxDrawerContainer').empty(); }, 300);
    },

    initTabs: function () {
        $('.tab-item').on('click', function () {
            $('.tab-item').removeClass('active');
            $('.tab-content').removeClass('active');

            $(this).addClass('active');
            const target = $(this).data('target');
            $(`#${target}`).addClass('active');
        });
    },

    // ==========================================
    // 2. AJAX CRUD POST ACTIONS
    // ==========================================

    // Lưu thông tin cơ bản (Thêm mới hoặc Cập nhật)
    saveAirline: function () {
        const data = {
            AirlineId: parseInt($('#editAirlineId').val() || 0),
            AirlineName: $('#editAirlineName').val(),
            IataCode: $('#editIataCode').val(),
            Status: $('#editStatus').val(),
            Description: "",
            LogoUrl: "",
            Country: "Vietnam",
            Email: "",
            PhoneNumber: ""
        };

        if (!data.AirlineName || !data.IataCode) {
            Swal.fire('Thiếu thông tin', 'Vui lòng nhập Tên hãng và Mã IATA.', 'warning');
            return;
        }

        AirlineApp.sendPostRequest('/manager/ticket-inventory/save-airline', data);
    },

    // Lưu chính sách hoa hồng (Version mới)
    saveCommercialVersion: function () {
        const data = {
            AirlineId: parseInt($('#policyAirlineId').val()),
            DomesticCommission: parseFloat($('#domComm').val() || 0),
            InternationalCommission: parseFloat($('#intlComm').val() || 0)
        };

        Swal.fire({
            title: 'Xác nhận chính sách',
            text: "Hệ thống sẽ lưu và áp dụng một phiên bản chính sách thương mại mới. Tiếp tục?",
            icon: 'question',
            showCancelButton: true,
            confirmButtonColor: '#0A66C2',
            confirmButtonText: 'Xác nhận áp dụng'
        }).then((result) => {
            if (result.isConfirmed) {
                AirlineApp.sendPostRequest('/manager/ticket-inventory/save-commercial-policy', data);
            }
        });
    },

    // Lưu Rule Engine (Hoàn / Đổi vé)
    saveRulesEngine: function () {
        const data = {
            AirlineId: parseInt($('#rulesAirlineId').val()),
            Rules: {
                Refund: {
                    IsAllowed: $('#refundAllowed').is(':checked'),
                    Fee: parseFloat($('#refundFee').val() || 0),
                    TimeLimitCondition: $('#refundCondition').val()
                },
                Reissue: {
                    IsAllowed: $('#reissueAllowed').is(':checked'),
                    Fee: parseFloat($('#reissueFee').val() || 0),
                    FareDifferenceApplies: true
                }
            }
        };

        AirlineApp.sendPostRequest('/manager/ticket-inventory/save-fare-rules', data);
    },

    // Helper method: Xử lý AJAX POST theo chuẩn [FromBody] và Tự động Reload
    sendPostRequest: function (url, payload) {
        Swal.fire({
            title: 'Đang xử lý...',
            allowOutsideClick: false,
            didOpen: () => { Swal.showLoading(); }
        });

        $.ajax({
            url: url,
            type: 'POST',
            contentType: 'application/json', // Bắt buộc cho ASP.NET Core [FromBody]
            headers: {
                "RequestVerificationToken": AirlineApp.getCsrfToken()
            },
            data: JSON.stringify(payload)
        })
            .done(function (res) {
                if (res.success) {
                    Swal.fire({
                        icon: 'success',
                        title: 'Thành công',
                        text: res.message,
                        timer: 1500,
                        showConfirmButton: false
                    }).then(() => {
                        // Tải lại trang để bảng danh sách cập nhật dữ liệu mới nhất
                        location.reload();
                    });
                } else {
                    Swal.fire('Lỗi nghiệp vụ', res.message, 'error');
                }
            })
            .fail(function (xhr) {
                Swal.fire('Lỗi kết nối', 'Không thể gửi dữ liệu tới máy chủ hoặc định dạng dữ liệu không hợp lệ.', 'error');
                console.error("API Error Detail:", xhr.responseText);
            });
    },

    // ==========================================
    // 3. UTILITY ACTIONS
    // ==========================================

    // Đồng bộ từ các cổng GDS (Sabre, Amadeus, v.v.)
    syncAllGds: function () {
        Swal.fire('Tính năng mở rộng', 'Hệ thống đang được kết nối với cổng GDS để cập nhật lịch bay tự động.', 'info');
    },

    // Mở Drawer ở chế độ thêm mới (AirlineId = 0)
    openAddModal: function () {
        AirlineApp.openDetailDrawer(0);
    }
};

// Khởi chạy khi tài liệu sẵn sàng
$(document).ready(function () {
    AirlineApp.init();
});