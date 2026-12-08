// Marea: سكريبت عام للموقع كله
(function () {
    "use strict";

    // توكن الحماية من CSRF
    const csrfToken = () =>
        document.querySelector('meta[name="csrf-token"]')?.content ?? "";

    // تحديث عداد السلة في الهيدر
    function setCartCount(count) {
        document.querySelectorAll("[data-cart-count]").forEach((el) => {
            el.textContent = count;
            el.hidden = count <= 0;
        });
    }

    // عرض إشعار من JavaScript مع رابط اختياري
    function showToast(message, type = "success", link = null) {
        const stack = document.getElementById("toast-stack");
        if (!stack) return;

        const toast = document.createElement("div");

        toast.className =
            "toast" + (type === "error" ? " toast-error" : "");

        toast.setAttribute(
            "role",
            type === "error" ? "alert" : "status"
        );

        toast.setAttribute(
            "aria-live",
            type === "error" ? "assertive" : "polite"
        );

        toast.setAttribute("aria-atomic", "true");

        toast.dataset.bsDelay =
            type === "error" ? "7000" : "5000";

        const row = document.createElement("div");
        row.className = "d-flex align-items-start";

        const body = document.createElement("div");
        body.className = "toast-body";

        // textContent للحماية من XSS
        body.textContent = message;

        // رابط اختياري داخل الإشعار
        // نقبل المسارات الداخلية فقط
        if (
            link &&
            typeof link.href === "string" &&
            link.href.startsWith("/") &&
            !link.href.startsWith("//")
        ) {
            const anchor = document.createElement("a");

            anchor.href = link.href;
            anchor.textContent = link.text;
            anchor.className = "toast-link";

            body.append(" ", anchor);
        }

        const close = document.createElement("button");
        close.type = "button";
        close.className = "btn-close me-2 mt-2";

        close.setAttribute("data-bs-dismiss", "toast");
        close.setAttribute("aria-label", "Close");

        row.append(body, close);
        toast.append(row);

        stack.append(toast);

        // تنظيف DOM بعد اختفاء الإشعار
        toast.addEventListener("hidden.bs.toast", () => {
            toast.remove();
        });

        bootstrap.Toast.getOrCreateInstance(toast).show();
    }

    // عرض إشعارات TempData عند تحميل الصفحة
    document.querySelectorAll("#toast-stack .toast").forEach((el) => {
        bootstrap.Toast.getOrCreateInstance(el).show();
    });

    // تأكيد المستخدم قبل إرسال أي Form عليه data-confirm
    // Capture Phase عشان نشتغل قبل باقي المستمعين
    document.addEventListener("submit", (event) => {
        const form = event.target;

        if (
            form instanceof HTMLFormElement &&
            form.dataset.confirm &&
            !window.confirm(form.dataset.confirm)
        ) {
            event.preventDefault();

            // منع باقي المستمعين من التقاط حدث الإرسال
            event.stopImmediatePropagation();
        }
    }, true);

    // API عام لباقي صفحات الموقع
    window.Marea = {
        csrfToken,
        setCartCount,
        showToast
    };

})();