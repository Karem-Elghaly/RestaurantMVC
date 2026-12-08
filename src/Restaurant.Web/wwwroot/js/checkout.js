// صفحة الـ Checkout: معاينة كود الخصم، وتغيير نص الزرار حسب طريقة الدفع
(function () {
    "use strict";

    const form = document.querySelector("[data-checkout]");
    if (!form) return;

    const promoInput = form.querySelector("[data-promo-input]");
    const promoButton = form.querySelector("[data-promo-apply]");
    const promoMessage = form.querySelector("[data-promo-message]");
    const discountRow = form.querySelector("[data-discount-row]");
    const discountEl = form.querySelector("[data-discount]");
    const totalEl = form.querySelector("[data-total]");
    const submit = form.querySelector("[data-submit]");
    const submitLabel = form.querySelector("[data-submit-label]");
    const cardHint = form.querySelector("[data-card-hint]");

    // ---------- كود الخصم ----------
    function setMessage(text, isError) {
        promoMessage.textContent = text;
        promoMessage.classList.toggle("field-error", isError);
        promoMessage.classList.toggle("promo-ok", !isError && text !== "");
    }

    // نرجّع الملخص للحالة الأصلية (من غير خصم)
    function resetPreview() {
        discountRow.hidden = true;
        totalEl.textContent = totalEl.dataset.original;
        setMessage("", false);
    }

    async function applyPromo() {
        const code = promoInput.value.trim();
        if (!code) { resetPreview(); setMessage("Enter a promo code.", true); return; }

        promoButton.disabled = true;
        try {
            const body = new FormData();
            body.append("code", code);

            const response = await fetch(promoButton.dataset.url, {
                method: "POST",
                body,
                headers: { "X-Requested-With": "XMLHttpRequest", RequestVerificationToken: Marea.csrfToken() }, // التوكن في الهيدر لأن الفورم ده مش جوه الفورم الأصلي
                credentials: "same-origin",
            });
            const data = await response.json().catch(() => null);

            if (!response.ok || !data?.success) {
                resetPreview();
                setMessage(data?.message ?? "We couldn't check that code. Try again.", true);
                return;
            }

            discountEl.textContent = "\u2212" + data.discount; // علامة ناقص حقيقية
            discountRow.hidden = false;
            totalEl.textContent = data.total;
            setMessage(data.message, false);
        } catch {
            setMessage("Network problem. Check your connection and try again.", true);
        } finally {
            promoButton.disabled = false;
        }
    }

    promoButton.addEventListener("click", applyPromo);

    // Enter جوه حقل الكود كان هيبعت الطلب كله، فبنحوله لـ "Apply"
    promoInput.addEventListener("keydown", (event) => {
        if (event.key === "Enter") { event.preventDefault(); applyPromo(); }
    });

    // لو غيّر الكود بعد المعاينة، المعاينة القديمة تبقى مش صح فنشيلها (والسيرفر هيتحقق من الكود وقت الإرسال)
    promoInput.addEventListener("input", resetPreview);

    // ---------- طريقة الدفع ----------
    function updatePaymentUi() {
        const card = form.querySelector('input[name="Form.PaymentMethod"][value="Stripe"]')?.checked === true;
        submitLabel.textContent = card ? "Continue to payment" : "Place order"; // الزرار بيقول اللي هيحصل فعلاً
        cardHint.hidden = !card;
    }
    form.querySelectorAll('input[name="Form.PaymentMethod"]').forEach((radio) => radio.addEventListener("change", updatePaymentUi));
    updatePaymentUi();

    // ---------- منع الإرسال المزدوج ----------
    // الحدث ده مبيتنفذش لو الـ HTML5 Validation رفضت الفورم، فمفيش خطر نقفل الزرار على فورم ناقص
    form.addEventListener("submit", () => { submit.disabled = true; });

    // لو المستخدم رجع بزرار Back، المتصفح ممكن يرجّع الصفحة والزرار مقفول
    window.addEventListener("pageshow", () => { submit.disabled = false; });
})();