document.addEventListener('DOMContentLoaded', () => {
    // 0. KHỞI TẠO BIẾN CỤC BỘ
    const body = document.querySelector('body'),
        sidebar = body.querySelector('.sidebar'),
        toggle = body.querySelector(".toggle"),
        navItems = document.querySelectorAll(".nav-item.has-submenu"),
        allSubLinks = document.querySelectorAll(".sub-link"),
        singleNavLinks = document.querySelectorAll(".single-link"),
        darkModeToggle = document.getElementById("darkModeToggle"),
        modeText = document.querySelector(".mode-text"),
        modeTooltip = document.querySelector(".mode-tooltip"),
        moonIcon = document.querySelector(".moon-icon");

    // ==========================================
    // 1. DARK MODE LOGIC (Lưu bằng LocalStorage)
    // ==========================================
    if (localStorage.getItem("theme") === "dark") {
        body.classList.add("dark");
        updateDarkModeUI(true);
    }

    if (darkModeToggle) {
        darkModeToggle.addEventListener("click", () => {
            body.classList.toggle("dark");
            const isDark = body.classList.contains("dark");

            localStorage.setItem("theme", isDark ? "dark" : "light");
            updateDarkModeUI(isDark);
        });
    }

    function updateDarkModeUI(isDark) {
        if (!modeText || !modeTooltip || !moonIcon) return;
        if (isDark) {
            modeText.innerText = "Light Mode";
            modeTooltip.innerText = "Light Mode";
            moonIcon.classList.replace("bx-moon", "bx-sun");
        } else {
            modeText.innerText = "Dark Mode";
            modeTooltip.innerText = "Dark Mode";
            moonIcon.classList.replace("bx-sun", "bx-moon");
        }
    }

    // ==========================================
    // 2. SIDEBAR TOGGLE (Lưu bằng LocalStorage)
    // ==========================================
    // Khôi phục trạng thái thu gọn nếu user đã bấm trước đó
    if (localStorage.getItem("sidebar") === "closed") {
        sidebar.classList.add("close");
    }

    if (toggle) {
        toggle.addEventListener("click", () => {
            sidebar.classList.toggle("close");

            if (sidebar.classList.contains("close")) {
                localStorage.setItem("sidebar", "closed");
                // Khi thu nhỏ sidebar, tự động đóng các menu đang mở để giao diện gọn gàng
                navItems.forEach(item => item.classList.remove("open"));
            } else {
                localStorage.setItem("sidebar", "open");
            }
        });
    }

    // ==========================================
    // 3. XỬ LÝ GIAO DIỆN SUBMENU (Grid Animation)
    // ==========================================
    // Tự động bọc nội dung submenu để CSS transition (0fr -> 1fr) chạy mượt mà
    navItems.forEach(item => {
        const submenu = item.querySelector('.submenu');
        if (submenu && !submenu.querySelector('.submenu-inner')) {
            const innerHTML = submenu.innerHTML;
            submenu.innerHTML = `<div class="submenu-inner">${innerHTML}</div>`;
        }
    });

    // ==========================================
    // 4. ACCORDION MENU LOGIC (Chỉ mở 1 tab)
    // ==========================================
    navItems.forEach(item => {
        const parentLink = item.querySelector(".nav-link");
        if (parentLink) {
            parentLink.addEventListener("click", (e) => {
                e.preventDefault();

                // Nếu thanh bên đang thu gọn, click vào thẻ cha sẽ tự động bung Sidebar ra
                if (sidebar.classList.contains("close")) {
                    sidebar.classList.remove("close");
                    localStorage.setItem("sidebar", "open");
                }

                // Kiểm tra xem thẻ hiện tại có đang mở không
                const isOpen = item.classList.contains("open");

                // ĐÓNG TẤT CẢ các module khác lại
                navItems.forEach(other => {
                    other.classList.remove("open");
                });

                // Nếu thẻ hiện tại lúc nãy đang đóng, thì mở nó ra
                if (!isOpen) {
                    item.classList.add("open");
                }
            });
        }
    });

    // ==========================================
    // 5. TRẠNG THÁI ACTIVE TỨC THỜI (Visual Feedback)
    // ==========================================
    function clearAllActiveStates() {
        document.querySelectorAll(".sub-link, .single-link").forEach(el => {
            el.classList.remove("active");
        });
    }

    // Khi click vào chức năng con (Nhân viên, Bảng lương,...)
    allSubLinks.forEach(link => {
        link.addEventListener("click", function () {
            clearAllActiveStates();
            this.classList.add("active");
        });
    });

    // Khi click vào Menu cấp 1 không có con (Dashboard, Cá nhân,...)
    singleNavLinks.forEach(link => {
        link.addEventListener("click", function () {
            clearAllActiveStates();
            this.classList.add("active");

            // Đóng tất cả menu con vì user đang chọn menu đơn
            navItems.forEach(item => item.classList.remove("open"));
        });
    });
});