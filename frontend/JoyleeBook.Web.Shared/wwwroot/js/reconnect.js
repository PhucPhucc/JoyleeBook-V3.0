(() => {
    const modal = document.getElementById("components-reconnect-modal");
    if (!modal) {
        return;
    }

    const root = document.documentElement;

    // Reload/điều hướng: ẩn overlay để không thấy UI reconnect của trang cũ.
    const markUnloading = () => root.classList.add("jl-page-unloading");
    window.addEventListener("beforeunload", markUnloading);
    window.addEventListener("pagehide", markUnloading);
    window.addEventListener("pageshow", () => root.classList.remove("jl-page-unloading"));

    modal.addEventListener("click", async (event) => {
        const button = event.target.closest("[data-reconnect-action]");
        if (!button || !modal.contains(button)) {
            return;
        }

        const action = button.getAttribute("data-reconnect-action");
        if (action === "reload") {
            event.preventDefault();
            window.location.reload();
            return;
        }

        if (action !== "retry") {
            return;
        }

        event.preventDefault();
        button.disabled = true;

        try {
            if (!window.Blazor || typeof window.Blazor.reconnect !== "function") {
                window.location.reload();
                return;
            }

            const reconnected = await window.Blazor.reconnect();
            if (reconnected) {
                modal.classList.remove(
                    "components-reconnect-show",
                    "components-reconnect-failed",
                    "components-reconnect-rejected");
                modal.classList.add("components-reconnect-hide");
            } else {
                // Server đã trả lời nhưng circuit không còn: chỉ reload mới phục hồi được.
                window.location.reload();
            }
        } catch {
            // Server vẫn chưa liên lạc được: giữ trạng thái failed để người dùng thử lại.
        } finally {
            button.disabled = false;
        }
    });
})();
