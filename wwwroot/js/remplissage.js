(function () {
    const url = "/Caisse/Guichet/RemplissageData";
    const tbody = document.querySelector("#remplissageTable tbody");
    const lastRefreshEl = document.getElementById("lastRefresh");

    function escapeHtml(text) {
        const div = document.createElement("div");
        div.textContent = text ?? "";
        return div.innerHTML;
    }

    function renderRows(items) {
        if (!tbody) return;

        if (!Array.isArray(items) || items.length === 0) {
            tbody.innerHTML = `<tr><td colspan="4" class="text-center text-muted">Aucune séance aujourd'hui.</td></tr>`;
            return;
        }

        tbody.innerHTML = items.map(item => {
            const pct = Number(item.pourcentage ?? 0);
            const safePct = Math.max(0, Math.min(100, pct));
            const colorClass = safePct >= 90 ? "bg-danger" : safePct >= 60 ? "bg-warning text-dark" : "bg-success";

            return `
                <tr>
                    <td>${escapeHtml(item.seance)}</td>
                    <td>${Number(item.vendus ?? 0)}</td>
                    <td>${Number(item.capacite ?? 0)}</td>
                    <td>
                        <div class="progress">
                            <div class="progress-bar ${colorClass}" role="progressbar" style="width: ${safePct}%;">
                                ${safePct}%
                            </div>
                        </div>
                    </td>
                </tr>
            `;
        }).join("");
    }

    async function refreshRemplissage() {
        try {
            const response = await fetch(url, { cache: "no-store" });
            if (!response.ok) return;
            const data = await response.json();
            renderRows(data);
            if (lastRefreshEl) {
                lastRefreshEl.textContent = new Date().toLocaleTimeString();
            }
        } catch (err) {
            console.error("Erreur rafraîchissement remplissage :", err);
        }
    }

    refreshRemplissage();
    setInterval(refreshRemplissage, 15000);
})();
