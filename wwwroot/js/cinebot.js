(function () {
    const root = document.getElementById('cinebot-widget-container');
    if (!root) return;

    root.innerHTML = `
        <div id="cinebot-panel" class="cinebot-panel" hidden role="dialog" aria-label="Assistant virtuel CinéBot IA">
            <div class="cinebot-header">
                <div class="d-flex align-items-center gap-2">
                    <img src="/images/ai-logo.svg" alt="CinéBot IA" class="cine-ai-logo" style="width: 30px; height: 30px;" />
                    <div>
                        <div class="cinebot-title">CinéBot IA</div>
                        <div class="cinebot-status">Assistant catalogue, horaires &amp; tarifs</div>
                    </div>
                </div>
                <button type="button" id="cinebot-close" class="cinebot-close" aria-label="Fermer CinéBot">&times;</button>
            </div>
            <div id="cinebot-messages" class="cinebot-messages" aria-live="polite">
                <div class="cinebot-msg cinebot-msg-bot">
                    Bonjour ! Posez-moi une question sur les films à l'affiche, les séances ou nos tarifs en MAD.
                </div>
            </div>
            <div class="cinebot-chips">
                <button type="button" class="cinebot-chip" data-q="Quels films passent ce soir ?">Séances du jour</button>
                <button type="button" class="cinebot-chip" data-q="Quels sont les tarifs salle VIP ?">Tarifs VIP</button>
                <button type="button" class="cinebot-chip" data-q="Comment fonctionne la carte de fidélité ?">Fidélité</button>
            </div>
            <form id="cinebot-form" class="cinebot-form">
                <input id="cinebot-input" type="text" maxlength="400" class="cinebot-input" placeholder="Écrivez votre question..." autocomplete="off" />
                <button type="submit" id="cinebot-send" class="cinebot-send" aria-label="Envoyer">Envoyer</button>
            </form>
        </div>
        <button type="button" id="cinebot-launcher" class="cinebot-launcher" aria-expanded="false" aria-controls="cinebot-panel">
            <img src="/images/ai-logo.svg" alt="" class="cine-ai-logo" aria-hidden="true" />
            <span>CinéBot IA</span>
        </button>
    `;

    const panel = document.getElementById('cinebot-panel');
    const launcher = document.getElementById('cinebot-launcher');
    const closeBtn = document.getElementById('cinebot-close');
    const form = document.getElementById('cinebot-form');
    const input = document.getElementById('cinebot-input');
    const messages = document.getElementById('cinebot-messages');
    const sendBtn = document.getElementById('cinebot-send');

    function toggle(open) {
        panel.hidden = !open;
        launcher.setAttribute('aria-expanded', open ? 'true' : 'false');
        if (open) input.focus();
    }

    function appendMessage(text, isUser) {
        const el = document.createElement('div');
        el.className = 'cinebot-msg ' + (isUser ? 'cinebot-msg-user' : 'cinebot-msg-bot');
        el.textContent = text;
        messages.appendChild(el);
        messages.scrollTop = messages.scrollHeight;
        return el;
    }

    async function ask(question) {
        const q = question.trim();
        if (!q) return;

        appendMessage(q, true);
        input.value = '';
        sendBtn.disabled = true;
        const typing = appendMessage('Réflexion en cours...', false);

        try {
            const res = await fetch('/Assistant/Ask', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ question: q })
            });
            const data = await res.json();
            typing.textContent = data.answer || "Désolé, je n'ai pas pu répondre pour le moment.";
        } catch {
            typing.textContent = "Service temporairement indisponible. Réessayez dans un instant.";
        } finally {
            sendBtn.disabled = false;
            messages.scrollTop = messages.scrollHeight;
        }
    }

    launcher.addEventListener('click', () => toggle(panel.hidden));
    closeBtn.addEventListener('click', () => toggle(false));
    form.addEventListener('submit', e => {
        e.preventDefault();
        ask(input.value);
    });
    root.querySelectorAll('.cinebot-chip').forEach(btn => {
        btn.addEventListener('click', () => ask(btn.dataset.q || ''));
    });
})();
