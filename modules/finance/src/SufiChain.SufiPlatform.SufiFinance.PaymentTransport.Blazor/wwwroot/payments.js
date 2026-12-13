export function submitPaymentForm(formId) {
    const form = document.getElementById(formId);
    if (form instanceof HTMLFormElement) {
        form.requestSubmit();
    }
}
