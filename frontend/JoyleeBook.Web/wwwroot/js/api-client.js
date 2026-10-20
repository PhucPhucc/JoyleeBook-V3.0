export async function request(baseUrl, path, options = {}) {
    const response = await fetch(new URL(path, baseUrl), {
        ...options,
        signal: options.signal ?? AbortSignal.timeout(10000)
    });
    if (!response.ok) throw new Error(`HTTP ${response.status}`);
    return response.json();
}

const services = [
    { name: "Authentication", path: "auth" },
    { name: "Series", path: "series" },
    { name: "Chapters", path: "chapters" },
    { name: "Library", path: "library" },
    { name: "Community", path: "comments" },
    { name: "Notification", path: "notifications" },
    { name: "User", path: "profiles" }
];

async function refresh() {
    const container = document.querySelector("#services");
    const button = document.querySelector("#refresh");
    if (!container || !button || button.disabled) return;

    button.disabled = true;
    container.replaceChildren();

    try {
        await Promise.all(services.map(async ({ name, path }) => {
            const row = document.createElement("p");
            const status = document.createElement("span");
            status.textContent = `${name}: ${container.dataset.checking} `;
            row.append(status);

            if (container.dataset.docs === "true") {
                const link = document.createElement("a");
                link.href = new URL(`/docs/${name.toLowerCase()}/swagger/index.html`, container.dataset.gateway);
                link.textContent = container.dataset.swagger;
                row.append(link);
            }

            container.append(row);
            try {
                const result = await request(container.dataset.gateway, `/api/${path}/health`);
                status.textContent = `${name}: ${result.status} ✓ `;
            } catch (error) {
                status.textContent = `${name}: ${container.dataset.unavailable} (${error.message}) `;
            }
        }));
    } finally {
        button.disabled = false;
    }
}

document.addEventListener("click", event => {
    if (event.target.closest("#refresh")) refresh();
});

refresh();
globalThis.Blazor?.addEventListener("enhancedload", refresh);
