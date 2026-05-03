document.addEventListener("DOMContentLoaded", () => {
    const API_BASE = "/Staff/FlightAudit";
    let filterState = { flightId: null, actionType: "", fromDate: null, toDate: null, page: 1, pageSize: 15 };
    let currentLoadedFlights = []; // Dùng để mock tính năng Check ID nội bộ

    // Elements
    const auditLogBody = document.getElementById("auditLogBody");
    const alertContainer = document.getElementById("alertContainer");
    const statusModal = document.getElementById("statusModal");
    const updateForm = document.getElementById("statusUpdateForm");
    const emptyState = document.getElementById("emptyState");

    // Init
    fetchDashboard();
    fetchLogs();

    // 1. FETCH DASHBOARD (Hero KPI & Alerts)
    async function fetchDashboard() {
        try {
            const res = await fetch(`${API_BASE}/GetDashboardStats`);
            const data = await res.json();

            // Populate Text & Numbers
            document.getElementById("stat-ontime").innerHTML = data.onTimeRate + "%";
            document.getElementById("stat-total").innerHTML = data.totalFlights;
            document.getElementById("stat-delay").innerHTML = data.totalDelays;
            document.getElementById("stat-cancel").innerHTML = data.totalCancels;

            // Animate Progress Bar
            setTimeout(() => {
                document.getElementById("progress-ontime").style.width = data.onTimeRate + "%";
            }, 300);

            // Contextual Alerts
            if (data.activeAlerts && data.activeAlerts.length > 0) {
                alertContainer.innerHTML = data.activeAlerts.map(alert => `
                    <div class="alert-banner ${alert.severity.toLowerCase()}">
                        <span class="alert-title">${alert.title}</span>
                        <span class="alert-msg">${alert.message}</span>
                    </div>
                `).join('');
            } else {
                alertContainer.innerHTML = '<p style="color:var(--clr-text-mut); font-size:13px;">Không có cảnh báo nào.</p>';
            }
        } catch (e) { console.error("Lỗi Dashboard:", e); }
    }

    // 2. FETCH LOGS & RENDER (with Skeletons & Quick Actions)
    async function fetchLogs() {
        // Show Skeleton
        auditLogBody.innerHTML = Array(5).fill(`<tr><td colspan="5"><div class="skeleton" style="width:100%; height:40px;"></div></td></tr>`).join('');
        emptyState.classList.add("hidden");

        try {
            const res = await fetch(`${API_BASE}/GetAuditLogs`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(filterState)
            });
            const data = await res.json();
            currentLoadedFlights = data.items; // Lưu cache để dùng cho nút Check ID

            if (data.items.length === 0) {
                auditLogBody.innerHTML = "";
                emptyState.classList.remove("hidden");
                return;
            }

            auditLogBody.innerHTML = data.items.map(log => {
                // Formatting Diff UI
                let statusHtml = log.statusChange.isChanged ?
                    `<div class="diff-old">${log.statusChange.oldValue || 'Trống'}</div>
                     <div class="diff-new"><i class="fas fa-long-arrow-alt-right"></i> ${log.statusChange.newValue}</div>`
                    : `<div><span class="badge" style="background:#F1F5F9; color:#475569">${log.statusChange.newValue}</span></div>`;

                let scheduleHtml = log.scheduleChange.isChanged && log.scheduleChange.newValue ?
                    `<div style="font-size:13px; margin-top:4px; color:var(--clr-warning)"><i class="fas fa-clock"></i> ${new Date(log.scheduleChange.newValue).toLocaleString('vi-VN')}</div>`
                    : '';

                // Extract Flight ID from string if needed, or use directly
                let fId = log.flightId;

                return `
                <tr>
                    <td>
                        <strong style="color:var(--clr-navy); font-size:13px;">${log.updatedAtRelative}</strong>
                        <div style="font-size:12px; color:var(--clr-text-mut); margin-top:4px;">${new Date(log.updatedAt).toLocaleTimeString('vi-VN')}</div>
                    </td>
                    <td>
                        <span style="font-weight:700; color:var(--clr-navy); font-size:15px;">${log.flightNumber}</span>
                        <div style="font-size:12px; color:var(--clr-text-mut); margin-top:4px;">ID: ${log.flightId}</div>
                    </td>
                    <td>
                        ${statusHtml}
                        ${scheduleHtml}
                    </td>
                    <td>
                        <div style="display:flex; align-items:center; gap:12px;">
                            <img src="${log.userAvatarUrl}" style="width:32px; height:32px; border-radius:50%; background:#e2e8f0;">
                            <div>
                                <div style="font-weight:600; color:var(--clr-navy); font-size:13px;">${log.updatedByName}</div>
                                <div style="font-size:12px; color:var(--clr-text-mut);">${log.reason}</div>
                            </div>
                        </div>
                    </td>
                    <td>
                        <div class="quick-actions">
                            <button class="btn-action" title="Cập nhật nhanh" onclick="window.triggerQuickAction(${fId})">
                                <i class="fas fa-edit"></i>
                            </button>
                            <button class="btn-action delay" title="Báo trễ chuyến" onclick="window.triggerQuickAction(${fId}, 'Trễ')">
                                <i class="fas fa-exclamation-triangle"></i>
                            </button>
                        </div>
                    </td>
                </tr>`;
            }).join('');
        } catch (e) {
            console.error("Lỗi Logs:", e);
            auditLogBody.innerHTML = `<tr><td colspan="5" class="text-error text-center">Lỗi tải dữ liệu.</td></tr>`;
        }
    }

    // 3. SMART MODAL LOGIC (Auto-fill & Quick Actions)
    const btnOpenUpdateModal = document.getElementById("btnOpenUpdateModal");
    const previewCard = document.getElementById("flightPreviewCard");

    // Mở modal chuẩn
    btnOpenUpdateModal.addEventListener("click", () => {
        resetModal();
        statusModal.classList.add("active");
    });

    // Hàm toàn cục cho Quick Action từ Table
    window.triggerQuickAction = (flightId, forceStatus = null) => {
        resetModal();
        document.getElementById("field-flightId").value = flightId;
        simulateFlightCheck(flightId); // Tự động load preview

        if (forceStatus) {
            document.getElementById("field-newStatus").value = forceStatus;
        }
        statusModal.classList.add("active");
    };

    // Nút "Kiểm tra" trong Modal (Mô phỏng Auto-fill bằng cách tìm trong list cache)
    document.getElementById("btnCheckFlight").addEventListener("click", () => {
        let val = document.getElementById("field-flightId").value;
        if (val) simulateFlightCheck(val);
    });

    async function simulateFlightCheck(id) {
        const previewStatus = document.getElementById("preview-status");
        const previewNumber = document.getElementById("preview-number");
        const previewTime = document.getElementById("preview-time");
        const previewGate = document.getElementById("preview-gate");

        previewStatus.textContent = "Đang kiểm tra...";
        previewCard.classList.remove("hidden");

        try {
            const res = await fetch(`${API_BASE}/GetFlightById/${id}`);
            if (res.ok) {
                const flight = await res.json();
                previewStatus.textContent = flight.status;
                previewNumber.textContent = flight.flightNumber;
                previewTime.textContent = new Date(flight.time).toLocaleString('vi-VN');
                previewGate.textContent = flight.gate;

                // Tự động chọn trạng thái hiện tại trong dropdown
                document.getElementById("field-newStatus").value = flight.status;
            } else {
                previewStatus.textContent = "Không tìm thấy chuyến bay này";
                previewNumber.textContent = "ID: " + id;
            }
        } catch (err) {
            previewStatus.textContent = "Lỗi kết nối";
        }
    }

    function resetModal() {
        updateForm.reset();
        previewCard.classList.add("hidden");
    }

    // Đóng modal
    document.querySelectorAll(".close-modal").forEach(btn => {
        btn.addEventListener("click", () => { statusModal.classList.remove("active"); });
    });

    // Nút Refresh
    document.getElementById("btnRefresh").addEventListener("click", () => {
        fetchDashboard(); fetchLogs();
    });

    // 4. SUBMIT FORM
    updateForm.addEventListener("submit", async (e) => {
        e.preventDefault();
        const submitBtn = document.getElementById("btnSubmitUpdate");
        submitBtn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Đang xử lý...';
        submitBtn.disabled = true;

        const model = {
            flightId: parseInt(document.getElementById("field-flightId").value),
            newStatus: document.getElementById("field-newStatus").value,
            newTime: document.getElementById("field-newTime").value || null,
            newGate: document.getElementById("field-newGate").value,
            reason: document.getElementById("field-reason").value.trim()
        };

        if (model.reason.length < 10) {
            alert("Vui lòng nhập lý do thay đổi chi tiết hơn (ít nhất 10 ký tự).");
            resetBtnState();
            return;
        }

        try {
            const res = await fetch(`${API_BASE}/UpdateFlightStatus`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(model)
            });

            const result = await res.json();

            if (res.ok) {
                // Toast notification (mô phỏng alert bằng timeout)
                setTimeout(() => {
                    alert("Cập nhật thành công!");
                    statusModal.classList.remove("active");
                    fetchDashboard(); fetchLogs();
                }, 300);
            } else {
                let errorMsg = result.message;
                if (!errorMsg && result.errors) errorMsg = Object.values(result.errors).flat().join('\n');
                alert("Lỗi cập nhật:\n" + (errorMsg || "Dữ liệu không thay đổi hoặc không hợp lệ."));
            }
        } catch (err) {
            alert("Lỗi kết nối máy chủ. Vui lòng thử lại.");
        } finally {
            resetBtnState();
        }

        function resetBtnState() {
            submitBtn.innerHTML = 'Xác nhận cập nhật';
            submitBtn.disabled = false;
        }
    });
});