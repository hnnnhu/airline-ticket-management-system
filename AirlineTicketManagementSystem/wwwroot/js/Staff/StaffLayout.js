document.addEventListener("DOMContentLoaded", () => {
    const body = document.querySelector('body');
    const sidebar = body.querySelector('nav');
    const toggleBtn = body.querySelector(".toggle");
    const modeSwitch = body.querySelector(".toggle-switch");
    const modeText = body.querySelector(".mode-text");
    const submenuTriggers = document.querySelectorAll(".has-submenu > .nav-link");

    // 1. Phục hồi trạng thái Sidebar từ LocalStorage
    if (localStorage.getItem("sidebar-status") === "closed") {
        sidebar.classList.add("close");
    }

    // 2. Nút bấm Mở/Đóng Sidebar
    toggleBtn.addEventListener("click", () => {
        sidebar.classList.toggle("close");
        localStorage.setItem("sidebar-status", sidebar.classList.contains("close") ? "closed" : "open");

        // Khi đóng sidebar, tự động gập toàn bộ submenu lại
        if (sidebar.classList.contains("close")) {
            document.querySelectorAll(".has-submenu").forEach(item => item.classList.remove("open"));
        }
    });

    // 3. Logic Dark Mode (Áp dụng toàn trang)
    if (localStorage.getItem("theme") === "dark") {
        body.classList.add("dark");
        if (modeText) modeText.innerText = "Light Mode";
    }

    if (modeSwitch) {
        modeSwitch.addEventListener("click", () => {
            body.classList.toggle("dark");
            const isDark = body.classList.contains("dark");
            if (modeText) modeText.innerText = isDark ? "Light Mode" : "Dark Mode";
            localStorage.setItem("theme", isDark ? "dark" : "light");
        });
    }

    // 4. Logic Nghiệp vụ Accordion Menu 
    submenuTriggers.forEach(trigger => {
        trigger.addEventListener("click", (e) => {
            e.preventDefault();
            let parentLi = trigger.parentElement;

            // Nếu Sidebar đang đóng, tự động mở ra trước khi xổ menu
            if (sidebar.classList.contains("close")) {
                sidebar.classList.remove("close");
                localStorage.setItem("sidebar-status", "open");
            }

            // Logic đóng các menu khác
            document.querySelectorAll(".has-submenu").forEach(otherLi => {
                if (otherLi !== parentLi && otherLi.classList.contains("open")) {
                    otherLi.classList.remove("open");
                }
            });

            // Toggle menu hiện tại
            parentLi.classList.toggle("open");
        });
    });
});