{
    const panel = document.querySelector(".exam-activity");
    const status = document.getElementById("activity-connection");
    const content = document.getElementById("activity-content");
    let latestRequest = 0;

    function showStatus(text, connected = false) {
        status.textContent = text;
        status.dataset.connected = connected;
    }

    async function refreshActivity() {
        const request = ++latestRequest;
        try {
            const response = await fetch(panel.dataset.refreshUrl, { cache: "no-store" });
            if (request !== latestRequest) return;

            if (response.redirected || response.status === 401 || response.status === 403) {
                showStatus("Oturumu yenileyin");
                return;
            }
            if (!response.ok) throw new Error();

            const markup = await response.text();
            if (request === latestRequest) {
                content.innerHTML = markup;
                showStatus("Canlı", true);
            }
        } catch {
            if (request === latestRequest) showStatus("Güncellenemedi");
        }
    }

    if (!window.signalR) {
        showStatus("Bağlantı kurulamadı");
    } else {
        const connection = new signalR.HubConnectionBuilder()
            .withUrl(panel.dataset.hubUrl)
            .withAutomaticReconnect()
            .build();

        connection.on("ActivityChanged", refreshActivity);
        connection.onreconnecting(() => {
            latestRequest++;
            showStatus("Yeniden bağlanıyor");
        });
        connection.onreconnected(refreshActivity);
        connection.onclose(() => {
            latestRequest++;
            showStatus("Bağlantı kesildi");
        });

        connection.start().then(refreshActivity).catch(() => showStatus("Bağlantı kurulamadı"));
    }
}
