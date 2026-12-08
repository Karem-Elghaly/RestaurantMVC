// منطق الـ AJAX للسلة والمفضلة. أي فورم عليه data-ajax بيتبعت بـ fetch بدل ما الصفحة تتحمل من جديد
(function () {
    "use strict";

    const MAX_QTY_FALLBACK = 20;

    // تحديث ملخص السلة (الإجمالي وعدد القطع) في الصفحة
    function updateSummary(data) {
        document.querySelectorAll("[data-cart-total]").forEach((el) => (el.textContent = data.total));
        document.querySelectorAll("[data-cart-items]").forEach((el) => (el.textContent = data.count));
    }

    // شيل سطر من السلة، ولو السلة بقت فاضية نعيد تحميل الصفحة عشان تظهر حالة "السلة فاضية"
    function removeLine(line, data) {
        line.remove();
        updateSummary(data);
        if (data.isEmpty) window.location.reload();
    }

    // كل نوع فورم ليه Handler، والمفتاح هو قيمة data-ajax
    const handlers = {
        // إضافة صنف للسلة
        add(form, data, button) {
            Marea.setCartCount(data.count);
            Marea.showToast(data.message);
            if (button) {
                // رد فعل مباشر على ضغطة المستخدم: الزرار يقول "Added" لحظة
                const label = button.textContent;
                button.textContent = "Added";
                setTimeout(() => { button.textContent = label; }, 1500);
            }
        },

        // تغيير كمية سطر
        update(form, data) {
            Marea.setCartCount(data.count);
            const line = form.closest("[data-line]");
            if (!line) return;
            if (data.removed) { removeLine(line, data); return; } // الكمية وصلت صفر فالسطر اتشال

            const max = Number(line.closest("[data-max-qty]")?.dataset.maxQty ?? MAX_QTY_FALLBACK);
            line.querySelector("[data-qty-value]").textContent = data.quantity;     // الكمية المعروضة
            line.querySelector("[data-line-total]").textContent = data.lineTotal;   // إجمالي السطر

            // الفورمين بيبعتوا "الكمية الحالية - 1" و"+ 1"، فلازم نحدّث القيم المخفية
            line.querySelector('input[data-delta="-1"]').value = data.quantity - 1;
            const increase = line.querySelector('input[data-delta="1"]');
            increase.value = data.quantity + 1;
            increase.closest("form").querySelector("button").disabled = data.quantity >= max; // نقفل الزيادة عند الحد الأقصى

            updateSummary(data);
        },

        // حذف سطر
        remove(form, data) {
            Marea.setCartCount(data.count);
            const line = form.closest("[data-line]");
            if (line) removeLine(line, data);
        },

        // المفضلة
        favorite(form, data) {
            const button = form.querySelector("button[aria-pressed]");
            if (button) button.setAttribute("aria-pressed", String(data.isFavorite)); // الـ CSS بيلوّن القلب حسب القيمة دي
            Marea.showToast(data.message);

            // في صفحة المفضلة: الطبق اللي اتشال من المفضلة يختفي من القائمة
            const dish = form.closest("[data-dish]");
            if (dish && !data.isFavorite && dish.closest("[data-favorites-page]")) {
                const list = dish.parentElement;
                dish.remove();
                if (!list.querySelector("[data-dish]")) window.location.reload(); // القائمة فضيت
            }
        },
    };

    // Event Delegation: مستمع واحد على الصفحة كلها يلتقط submit لأي فورم عليه data-ajax (حتى اللي بيتضاف بعدين)
    document.addEventListener("submit", async (event) => {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || !form.matches("form[data-ajax]")) return;

        event.preventDefault(); // نمنع الإرسال العادي
        const button = event.submitter instanceof HTMLButtonElement ? event.submitter : null;
        if (button) button.disabled = true; // نمنع الضغط المزدوج

        let response;
        let data = null;
        try {
            response = await fetch(form.action, {
                method: "POST",
                body: new FormData(form), // بيشمل توكن الحماية من CSRF اللي الفورم ضافه أوتوماتيك
                headers: { "X-Requested-With": "XMLHttpRequest" }, // عشان السيرفر يعرف إنه طلب AJAX ويرد JSON
                credentials: "same-origin",
            });
            data = await response.json().catch(() => null);
        } catch {
            if (button) button.disabled = false;
            Marea.showToast("Network problem. Check your connection and try again.", "error");
            return;
        }
        if (button) button.disabled = false;

        if (response.status === 401) {
            // مش مسجل دخول (مثلاً ضغط على القلب)، نحوله لصفحة الدخول ونرجعه لنفس المكان بعدها
            window.location.href = "/Account/Login?returnUrl=" + encodeURIComponent(window.location.pathname + window.location.search);
            return;
        }

        if (!response.ok || !data?.success) {
            Marea.showToast(data?.message ?? "Something went wrong. Please try again.", "error");
            return;
        }

        handlers[form.dataset.ajax]?.(form, data, button);
    });
})();