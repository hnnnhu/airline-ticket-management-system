document.addEventListener("DOMContentLoaded", function () {
    initCheckboxes();
});

async function openDrawer(maChamCong) {
    const overlay = document.getElementById('drawerOverlay');
    const drawer = document.getElementById('rightDrawer');
    const contentDiv = document.getElementById('drawerContent');
    const template = document.getElementById('drawer-template').innerHTML;

    // Loading State
    contentDiv.innerHTML = `
        <div style="text-align:center; padding: 100px 20px; color: #6B7280;">
            <i data-lucide="loader-circle" class="spin" style="width:40px;height:40px;margin-bottom:16px;"></i>
            <p style="margin:0; font-weight:500;">Đang tải dữ liệu chi tiết...</p>
        </div>`;

    overlay.classList.add('active');
    drawer.classList.add('active');
    lucide.createIcons();

    try {
        const response = await fetch(`/hr/attendance/detail/${maChamCong}`);
        if (!response.ok) throw new Error('Lỗi kết nối máy chủ');
        const detail = await response.json();

        // 1. Logic Avatar Fallback an toàn 100%
        let avatarHTML = '';
        const initial = detail.hoTen ? detail.hoTen.charAt(0).toUpperCase() : 'U';

        if (!detail.avatar || detail.avatar.includes("default.png")) {
            avatarHTML = `<div class="emp-avatar-placeholder" style="width: 56px; height: 56px; font-size: 20px;">${initial}</div>`;
        } else {
            avatarHTML = `
                <img src="${detail.avatar}" class="emp-avatar" style="width: 56px; height: 56px;" 
                     onerror="this.style.display='none'; this.nextElementSibling.style.display='flex';">
                <div class="emp-avatar-placeholder" style="display:none; width: 56px; height: 56px; font-size: 20px;">${initial}</div>
            `;
        }

        // 2. Build Timeline
        let timelineHTML = '';
        detail.timeline.forEach(item => {
            let vnAction = item.hanhDong === "Check-in" ? "Giờ vào (Check-in)" :
                item.hanhDong === "Check-out" ? "Giờ ra (Check-out)" : item.hanhDong;
            timelineHTML += `
                <div class="timeline-item ${item.loaiHanhDong}">
                    <b>${item.thoiGian}</b> - ${vnAction}
                </div>`;
        });

        if (timelineHTML === '') {
            timelineHTML = '<p class="text-muted" style="font-size:13px; font-style:italic;">Chưa có dữ liệu ghi nhận.</p>';
        }

        // 3. Render
        const htmlRendered = template
            .replace(/\${AvatarHTML}/g, avatarHTML)
            .replace(/\${HoTen}/g, detail.hoTen)
            .replace(/\${ChucVu}/g, detail.chucVu)
            .replace(/\${CaLam}/g, detail.caLam)
            .replace(/\${TongPhutTre}/g, detail.tongPhutTre > 0 ? `Trễ ${detail.tongPhutTre} phút` : "Đúng giờ")
            .replace(/\${GpsLocation}/g, detail.gpsLocation)
            .replace(/\${DiaChiIP}/g, detail.diaChiIP)
            .replace(/\${ThietBi}/g, detail.thietBi)
            .replace(/\${TimelineHTML}/g, timelineHTML);

        contentDiv.innerHTML = htmlRendered;
        setTimeout(() => { lucide.createIcons(); }, 50);

    } catch (error) {
        contentDiv.innerHTML = `
            <div class="alert-banner alert-critical mt-4">
                <div class="alert-content">
                    <i data-lucide="alert-octagon"></i>
                    <span>Không thể lấy dữ liệu chi tiết.</span>
                </div>
            </div>`;
        lucide.createIcons();
    }
}

function closeDrawer() {
    document.getElementById('drawerOverlay').classList.remove('active');
    document.getElementById('rightDrawer').classList.remove('active');
}

// Logic Checkbox & Bulk Action giữ nguyên bản chất
let selectedRecordIds = [];

function initCheckboxes() {
    const checkAll = document.getElementById('checkAll');
    const checkboxes = document.querySelectorAll('.record-checkbox');
    const bulkBar = document.getElementById('bulkActionBar');
    const selectedCountSpan = document.getElementById('selectedCount');

    function updateBulkBar() {
        selectedRecordIds = Array.from(checkboxes).filter(cb => cb.checked).map(cb => parseInt(cb.value));
        selectedCountSpan.innerText = selectedRecordIds.length;
        if (selectedRecordIds.length > 0) bulkBar.classList.remove('hidden');
        else bulkBar.classList.add('hidden');
    }

    if (checkAll) {
        checkAll.addEventListener('change', (e) => {
            checkboxes.forEach(cb => cb.checked = e.target.checked);
            updateBulkBar();
        });
    }

    checkboxes.forEach(cb => cb.addEventListener('change', updateBulkBar));
}

function closeBulk() {
    const checkAll = document.getElementById('checkAll');
    if (checkAll) checkAll.checked = false;
    document.querySelectorAll('.record-checkbox').forEach(cb => cb.checked = false);
    document.getElementById('bulkActionBar').classList.add('hidden');
    selectedRecordIds = [];
}

async function submitBulkAction(actionType) {
    if (selectedRecordIds.length === 0) return;

    let actionName = actionType === 'Approve' ? 'Duyệt hợp lệ' : 'Đánh dấu vắng mặt';
    let lyDo = prompt(`Nhập lý do để [${actionName}] các nhân viên này:`);

    if (lyDo === null) return;
    if (lyDo.trim() === "") { alert("Vui lòng nhập lý do."); return; }

    const payload = { SelectedIds: selectedRecordIds, ActionType: actionType, LyDo: lyDo };

    try {
        const response = await fetch('/hr/attendance/bulk-action', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });
        const result = await response.json();
        if (response.ok && result.success) { alert(result.message); window.location.reload(); }
        else { alert("Lỗi: " + (result.message || "Không thể thực hiện.")); }
    } catch (error) { alert("Lỗi kết nối mạng."); }
}