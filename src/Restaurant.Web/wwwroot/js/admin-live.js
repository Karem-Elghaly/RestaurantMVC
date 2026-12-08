// إشعار لحظي للأدمن والموظفين لما طلب جديد يوصل
(function () {
    "use strict";

    if (typeof signalR === "undefined") return; // المكتبة مش محملة

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/orders")   // نفس الـ Hub، والسيرفر بيضيف الأدمن والموظف لمجموعة "staff" أول ما يتصلوا
        .withAutomaticReconnect()
        .build();

    connection.on("NewOrder", (payload) => {
        // إشعار برابط مباشر للطلب
        Marea.showToast("New order " + payload.orderNumber, "success", {
            href: "/Admin/Orders/Details/" + encodeURIComponent(payload.orderId),
            text: "View order",
        });

        // لو القائمة مفتوحة، نظهر شريط "في طلبات جديدة" بدل ما نغيّر الصفحة تحت إيد الأدمن وهو بيشتغل
        document.querySelectorAll("[data-new-orders]").forEach((el) => (el.hidden = false));
    });

    connection.start().catch(() => { /* مفيش اتصال لحظي، واللوحة بتفضل شغالة بالتحديث اليدوي */ });
})();