let mediaStream = null;
let scanInterval = null;

function getAntiForgeryToken() {
    const input = document.querySelector('input[name="__RequestVerificationToken"]');
    return input ? input.value : '';
}

async function demarrerCamera() {
    const video = document.getElementById('qrVideo');
    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
        afficherResultat('Inconnu', 'Caméra non disponible sur ce navigateur.');
        return;
    }

    mediaStream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } });
    video.srcObject = mediaStream;
    video.classList.remove('d-none');
    await video.play();

    const detector = ('BarcodeDetector' in window)
        ? new BarcodeDetector({ formats: ['qr_code'] })
        : null;

    clearInterval(scanInterval);
    scanInterval = setInterval(async () => {
        if (!detector || video.readyState < 2) return;
        const codes = await detector.detect(video);
        if (codes && codes.length > 0) {
            surQrDetecte(codes[0].rawValue);
        }
    }, 500);
}

function surQrDetecte(texte) {
    if (!texte) return;
    document.getElementById('refInput').value = texte;
    envoyerValidation(texte);
}

async function envoyerValidation(reference, billetId = null) {
    const payload = billetId ? { billetId } : { reference };
    const resp = await fetch('/Caisse/Controle/Valider', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': getAntiForgeryToken()
        },
        body: JSON.stringify(payload)
    });

    const data = await resp.json();
    afficherResultat(data.statut, data.message, data.ticket);
}

function afficherResultat(statut, message, ticket = null) {
    const zone = document.getElementById('resultatZone');
    zone.classList.remove('d-none', 'alert-success', 'alert-warning', 'alert-danger');

    const mapClass = {
        0: 'alert-success', // Valide
        1: 'alert-warning', // DejaUtilise
        2: 'alert-danger',  // Inconnu
        3: 'alert-warning', // SeanceNonConcernee
        4: 'alert-danger'   // Annule
    };
    zone.classList.add(mapClass[statut] || 'alert-secondary');

    const details = ticket
        ? ` — ${ticket.reference} (${ticket.filmTitre}, ${ticket.salleNom})`
        : '';
    zone.textContent = `${message}${details}`;
}

async function rechercherParNom() {
    const nom = document.getElementById('nomInput').value.trim();
    const resp = await fetch(`/Caisse/Controle/Rechercher?nom=${encodeURIComponent(nom)}`);
    const rows = await resp.json();

    const tbody = document.querySelector('#resultatsTable tbody');
    tbody.innerHTML = '';

    for (const t of rows) {
        const etat = t.estValide ? 'Déjà validé' : 'Disponible';
        const tr = document.createElement('tr');
        tr.innerHTML = `
            <td>${t.reference}</td>
            <td>${t.clientNom}</td>
            <td>${t.filmTitre}</td>
            <td>${new Date(t.dateHeureDebut).toLocaleString()}</td>
            <td>${etat}</td>
            <td><button class="btn btn-sm btn-success" ${t.estValide ? 'disabled' : ''} onclick="envoyerValidation(null, ${t.billetId})">Valider</button></td>
        `;
        tbody.appendChild(tr);
    }
}

document.addEventListener('DOMContentLoaded', () => {
    document.getElementById('btnValiderRef')?.addEventListener('click', () => {
        envoyerValidation(document.getElementById('refInput').value);
    });
    document.getElementById('btnCamera')?.addEventListener('click', demarrerCamera);
    document.getElementById('btnRecherche')?.addEventListener('click', rechercherParNom);
});
