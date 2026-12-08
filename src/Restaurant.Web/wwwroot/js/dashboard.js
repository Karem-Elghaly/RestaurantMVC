// الرسم البياني لمبيعات آخر 7 أيام
(function () {
    "use strict";

    const canvas = document.getElementById("sales-chart");
    const dataElement = document.getElementById("sales-data");
    if (!canvas || !dataElement || typeof Chart === "undefined") return; // الجدول بيغطي لو الرسم مش متاح

    const data = JSON.parse(dataElement.textContent); // البيانات من السيرفر
    const css = getComputedStyle(document.documentElement);
    const color = (name) => css.getPropertyValue(name).trim(); // بنقرا الألوان من نفس الـ Tokens بتاعة التصميم
    const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    Chart.defaults.font.family = color("--font-body");
    Chart.defaults.color = color("--muted");

    new Chart(canvas, {
        type: "bar",
        data: {
            labels: data.labels,
            datasets: [{
                label: "Sales (EGP)",
                data: data.sales,
                backgroundColor: color("--saffron"),
                borderRadius: 4,
                maxBarThickness: 48,
            }],
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,            // الارتفاع من الـ CSS (.chart-box)
            animation: reduceMotion ? false : { duration: 600 },
            plugins: {
                legend: { display: false },          // dataset واحد، فالـ Legend ملهاش لازمة
                tooltip: {
                    callbacks: {
                        label: (ctx) => "EGP " + ctx.parsed.y,
                        afterLabel: (ctx) => data.orders[ctx.dataIndex] + " orders",
                    },
                },
            },
            scales: {
                y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: color("--line") } },
                x: { grid: { display: false } },
            },
        },
    });
})();