export async function request(baseUrl, path, options = {}) {
    const response = await fetch(new URL(path, baseUrl), { ...options, signal: options.signal ?? AbortSignal.timeout(10000) });
    if (!response.ok) throw new Error(`HTTP ${response.status}`);
    return response.json();
}
const container = document.querySelector("#services");
const services = [{"name":"Authentication","path":"auth"},{"name":"Series","path":"series"},{"name":"Chapters","path":"chapters"},{"name":"Library","path":"library"},{"name":"Community","path":"comments"},{"name":"Notification","path":"notifications"}];
async function refresh() {
    const button = document.querySelector("#refresh");
    button.disabled = true;
    container.replaceChildren();
    await Promise.all(services.map(async ({ name, path }) => {
        const row = document.createElement("p");
        const status = document.createElement("span");
        status.textContent = `${name}: Đang kiểm tra… `;
        row.append(status);
        if (container.dataset.docs === "true") {
            const link = document.createElement("a");
            link.href = new URL(`/docs/${name.toLowerCase()}/swagger/index.html`, container.dataset.gateway);
            link.textContent = "Swagger";
            row.append(link);
        }
        container.append(row);
        try {
            const result = await request(container.dataset.gateway, `/api/${path}/health`);
            status.textContent = `${name}: ${result.status} ✓ `;
        } catch (error) { status.textContent = `${name}: Không sẵn sàng (${error.message}) `; }
    }));
    button.disabled = false;
}
if (container) {
    document.querySelector("#refresh").addEventListener("click", refresh);
    refresh();
}

