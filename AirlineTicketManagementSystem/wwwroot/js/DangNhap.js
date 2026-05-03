document.getElementById("loginForm").addEventListener("submit", async function (e) {
    e.preventDefault();

    const formData = new FormData(this);

    const res = await fetch('/Account/DangNhap', {
        method: 'POST',
        body: formData
    });

    const data = await res.json();
    const err = document.getElementById("loginError");

    if (!data.success) {
        err.innerText = data.message;
        err.style.display = "block";
        return;
    }

    // SUCCESS
    window.location.href = "/Home/Index";
});

document.getElementById("registerForm").addEventListener("submit", async function (e) {
    e.preventDefault();

    const formData = new FormData(this);

    const res = await fetch('/Account/DangKy', {
        method: 'POST',
        body: formData
    });

    const data = await res.json();

    const err = document.getElementById("registerError");
    const success = document.getElementById("registerSuccess");

    err.style.display = "none";
    success.style.display = "none";

    if (!data.success) {
        err.innerText = data.message;
        err.style.display = "block";
        return;
    }

    success.innerText = "Đăng ký thành công!";
    success.style.display = "block";

    // reset form
    document.getElementById("registerForm").reset();

    // chuyển về login sau 1.5s
    setTimeout(() => {
        document.querySelector(".container").classList.remove("sign-up-mode");
    }, 1500);
});