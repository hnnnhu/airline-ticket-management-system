/**
 * System Management Logic - Airline Ticket Management System
 * Xử lý Nhật ký hoạt động và Audit Log
 */

document.addEventListener("DOMContentLoaded", function () {
    console.log("Hệ thống giám sát vận hành đã sẵn sàng.");

    // 1. Tự động cập nhật thời gian "Cập nhật lần cuối" mỗi phút
    setInterval(updateSyncTime, 60000);

    // 2. Hiệu ứng Hover cho Timeline Items
    const timelineItems = document.querySelectorAll('.timeline-item');
    timelineItems.forEach(item => {
        item.addEventListener('mouseenter', () => {
            item.style.transform = 'translateX(5px)';
            item.style.transition = '0.3s ease';
        });
        item.addEventListener('mouseleave', () => {
            item.style.transform = 'translateX(0)';
        });
    });
});

/**
 * Lọc danh sách hoạt động theo Module (Tài chính, Kho vé, Nhân sự...)
 */
function filterByModule() {
    const selectedModule = document.getElementById('moduleSelector').value.toLowerCase();
    const items = document.querySelectorAll('.timeline-item');
    let hasResult = false;

    items.forEach(item => {
        const itemModule = item.getAttribute('data-module').toLowerCase();

        if (selectedModule === "" || itemModule === selectedModule) {
            item.style.display = 'flex';
            item.classList.add('animate-in');
            hasResult = true;
        } else {
            item.style.display = 'none';
        }
    });

    // Hiển thị trạng thái trống nếu không tìm thấy kết quả
    const emptyState = document.querySelector('.empty-state');
    if (emptyState) {
        emptyState.style.display = hasResult ? 'none' : 'block';
    }
}

/**
 * Cập nhật nhãn thời gian đồng bộ trên Header
 */
function updateSyncTime() {
    const now = new Date();
    const timeStr = now.getHours().toString().padStart(2, '0') + ":" +
        now.getMinutes().toString().padStart(2, '0') + ":" +
        now.getSeconds().toString().padStart(2, '0');

    const syncLabel = document.querySelector('.last-sync');
    if (syncLabel) {
        syncLabel.innerHTML = `Cập nhật lần cuối: ${timeStr}`;
    }
}

/**
 * Giả lập thông báo an ninh (Toast Notification)
 * Có thể gọi hàm này từ Controller qua SignalR trong tương lai
 */
function showSecurityAlert(message, type = 'info') {
    const toast = document.createElement('div');
    toast.className = `security-toast ${type}`;
    toast.innerHTML = `
        <i class="fa-solid fa-shield-halved"></i>
        <span>${message}</span>
    `;
    document.body.appendChild(toast);

    // Tự động xóa sau 5 giây
    setTimeout(() => {
        toast.style.opacity = '0';
        setTimeout(() => toast.remove(), 500);
    }, 5000);
}

// Thêm CSS animation cho JS bằng code
const style = document.createElement('style');
style.innerHTML = `
    @keyframes animateIn {
        from { opacity: 0; transform: translateY(10px); }
        to { opacity: 1; transform: translateY(0); }
    }
    .animate-in { animation: animateIn 0.3s ease forwards; }
    
    .security-toast {
        position: fixed; bottom: 20px; right: 20px;
        background: #333; color: white; padding: 15px 25px;
        border-radius: 10px; display: flex; align-items: center; gap: 10px;
        box-shadow: 0 10px 30px rgba(0,0,0,0.2); z-index: 9999;
        transition: 0.5s; border-left: 5px solid #6c5ce7;
    }
    .security-toast.warning { border-left-color: #f1c40f; }
`;
document.head.appendChild(style);