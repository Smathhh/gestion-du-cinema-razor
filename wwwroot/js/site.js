window.CineUtils = window.CineUtils || {
    formatPriceMad(amount) {
        const value = Number(amount);
        if (Number.isNaN(value)) return "0,00 MAD";
        return new Intl.NumberFormat("fr-MA", {
            style: "currency",
            currency: "MAD",
            minimumFractionDigits: 2
        }).format(value);
    },

    confirmAction(message = "Confirmer cette action ?") {
        return window.confirm(message);
    },

    copyToClipboard(text) {
        if (!text) return Promise.resolve(false);
        if (navigator.clipboard && window.isSecureContext) {
            return navigator.clipboard.writeText(text).then(() => true).catch(() => false);
        }
        const temp = document.createElement("textarea");
        temp.value = text;
        temp.style.position = "fixed";
        temp.style.left = "-9999px";
        document.body.appendChild(temp);
        temp.select();
        let ok = false;
        try {
            ok = document.execCommand("copy");
        } catch {
            ok = false;
        }
        document.body.removeChild(temp);
        return Promise.resolve(ok);
    }
};

$(function () {
    $("[data-confirm]").on("click", function (e) {
        const msg = $(this).data("confirm") || "Confirmer cette action ?";
        if (!window.CineUtils.confirmAction(msg)) {
            e.preventDefault();
        }
    });
});