document.addEventListener("DOMContentLoaded", async () => {
    const config = document.getElementById("dashboard-config");
    if (!config || typeof Chart === "undefined") return;

    const params = new URLSearchParams({
        debut: config.dataset.debut || "",
        fin: config.dataset.fin || ""
    });

    const url = config.dataset.url || "/Admin/Dashboard/DataJson";
    const res = await fetch(`${url}?${params}`);
    if (!res.ok) return;

    const data = await res.json();
    const frequentation = Array.isArray(data.frequentation) ? data.frequentation : [];
    const recettes = Array.isArray(data.recettes) ? data.recettes : [];
    const occupation = Array.isArray(data.occupation) ? data.occupation : [];

    const canvasFreq = document.getElementById("chartFrequentation");
    if (canvasFreq) {
        new Chart(canvasFreq, {
            type: "line",
            data: {
                labels: frequentation.map((x) => x.label),
                datasets: [{
                    label: "Places / jour",
                    data: frequentation.map((x) => x.valeur),
                    tension: 0.25
                }]
            },
            options: { responsive: true }
        });
    }

    const canvasRecettes = document.getElementById("chartRecettes");
    if (canvasRecettes) {
        new Chart(canvasRecettes, {
            type: "bar",
            data: {
                labels: recettes.map((x) => x.label),
                datasets: [{
                    label: "Recettes (MAD)",
                    data: recettes.map((x) => x.valeur)
                }]
            },
            options: { responsive: true }
        });
    }

    const canvasOccupation = document.getElementById("chartOccupation");
    if (canvasOccupation) {
        new Chart(canvasOccupation, {
            type: "bar",
            data: {
                labels: occupation.map((x) => x.nomSalle),
                datasets: [{
                    label: "Occupation (%)",
                    data: occupation.map((x) => x.tauxOccupation)
                }]
            },
            options: {
                responsive: true,
                scales: { y: { beginAtZero: true, max: 100 } }
            }
        });
    }
});
