// Token nằm trong cookie HttpOnly; script chỉ chuyển ticket do server cấp tới endpoint cùng origin.
// Xóa phiên cũ từng được lưu trong sessionStorage trước khi chuyển sang cookie.
window.sessionStorage.removeItem("joyleebook.auth.session");

window.joyleeAuth = {
    async send(method, path, ticket) {
        try {
            const response = await fetch(path, {
                method,
                credentials: "same-origin",
                headers: { "Content-Type": "application/json", "X-JoyleeBook-Auth": "1" },
                body: ticket === undefined ? undefined : JSON.stringify({ ticket })
            });
            return response.status;
        } catch {
            return 0;
        }
    },

    async persist(ticket) {
        return await this.send("POST", "/auth/session", ticket) === 204;
    },

    refresh(ticket) {
        return this.send("POST", "/auth/session/refresh", ticket);
    },

    async clear() {
        return await this.send("DELETE", "/auth/session") === 204;
    }
};
