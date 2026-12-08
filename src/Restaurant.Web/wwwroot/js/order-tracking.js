// صفحة الطلب: تتبع الحالة لحظياً عن طريق SignalR
(function () {
    "use strict";

    const tracker = document.querySelector("[data-order-tracker]");
    if (!tracker || typeof signalR === "undefined") return; // الصفحة بتفضل شغالة بالـ Refresh لو المكتبة مش محملة

    const orderId = Number(tracker.dataset.orderId);
    const steps = ["Pending", "Preparing", "OutForDelivery", "Delivered"]; // نفس ترتيب الخطوات في الـ HTML

    // تطبيق الحالة الجديدة على الصفحة
    function apply(status, text) {
        tracker.dataset.status = status;
        const index = steps.indexOf(status); // -1 لو Cancelled

        tracker.querySelectorAll("[data-step]").forEach((el) => {
            const i = Number(el.dataset.step);
            el.classList.toggle("is-done", index !== -1 && i < index);
            el.classList.toggle("is-current", i === index);
            if (i === index) el.setAttribute("aria-current", "step");
            else el.removeAttribute("aria-current");
        });

        // أي عنصر ليه data-visible-when بيظهر أو يختفي حسب الحالة الجديدة (زرار الإلغاء، رابط التقييم، بانر الإلغاء...)
        document.querySelectorAll("[data-visible-when]").forEach((el) => {
            el.hidden = !el.dataset.visibleWhen.split(" ").includes(status);
        });

        document.querySelectorAll("[data-status-text]").forEach((el) => (el.textContent = text));
        const live = document.querySelector("[data-status-live]");
        if (live) live.textContent = text; // قارئ الشاشة يقرا التغيير
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/orders")        // نفس الرابط اللي سجلناه في Program.cs
        .withAutomaticReconnect()       // لو النت قطع يحاول يرجع لوحده
        .build();

    // السيرفر بيبعت الحدث ده لما الأدمن يغيّر الحالة
    connection.on("OrderStatusChanged", (payload) => {
        if (payload.orderId !== orderId) return; // العميل ممكن يكون فاتح أكتر من صفحة طلب
        apply(payload.status, payload.statusText);
        Marea.showToast(payload.statusText, payload.status === "Cancelled" ? "error" : "success");
    });

    // لو الاتصال رجع بعد انقطاع، ممكن نكون فوّتنا تحديثات، فنحمّل الصفحة بالحالة الصح
    connection.onreconnected(() => window.location.reload());

    connection.start().catch(() => { /* مفيش اتصال لحظي، والصفحة بتفضل شغالة بالتحديث اليدوي */ });
})();