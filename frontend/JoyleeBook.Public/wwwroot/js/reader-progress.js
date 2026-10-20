window.joyleeReaderProgress = (() => {
    let state = null;

    // Trả -1 khi phần tử đã rời DOM (đang chuyển trang) để không báo nhầm 100%.
    function calculate(element) {
        if (!element.isConnected) return -1;
        const start = element.getBoundingClientRect().top + window.scrollY;
        const end = Math.max(start, start + element.scrollHeight - window.innerHeight);
        if (end <= start) return 100;
        return Math.min(100, Math.max(0, ((window.scrollY - start) / (end - start)) * 100));
    }

    function detach() {
        if (!state) return;
        window.removeEventListener("scroll", state.onScroll);
        window.removeEventListener("pagehide", state.onPageHide);
        clearTimeout(state.timer);
        state = null;
    }

    function attach(elementId, dotNetReference, chapterId, initialPercentage) {
        detach();
        const element = document.getElementById(elementId);
        if (!element) return false;

        const current = {
            element,
            chapterId,
            lastReported: -1,
            timer: 0,
            onScroll: null,
            onPageHide: null
        };

        const report = () => {
            current.timer = 0;
            const percentage = calculate(element);
            if (percentage < 0) return;
            if (Math.abs(percentage - current.lastReported) < 0.75 && percentage < 99) return;
            current.lastReported = percentage;
            dotNetReference.invokeMethodAsync("UpdateReadingProgress", chapterId, percentage, percentage >= 99)
                .catch(() => { });
        };

        current.onScroll = () => {
            if (current.timer) return;
            current.timer = window.setTimeout(report, 1500);
        };
        current.onPageHide = report;
        state = current;

        window.addEventListener("scroll", current.onScroll, { passive: true });
        window.addEventListener("pagehide", current.onPageHide);

        requestAnimationFrame(() => requestAnimationFrame(() => {
            if (state !== current) return;
            const percentage = Math.min(100, Math.max(0, Number(initialPercentage) || 0));
            if (percentage > 0) {
                const start = element.getBoundingClientRect().top + window.scrollY;
                const end = Math.max(start, start + element.scrollHeight - window.innerHeight);
                // "instant" để không bị scroll-behavior: smooth của trang biến thành cuộn có hiệu ứng.
                window.scrollTo({ top: start + ((end - start) * percentage / 100), behavior: "instant" });
            }
            current.lastReported = percentage;
        }));

        return true;
    }

    // Vị trí hiện tại của chương đang theo dõi; -1 nếu không phải chương đó,
    // phần tử đã rời DOM hoặc vị trí chưa đổi từ lần báo gần nhất.
    function getCurrentPercentage(chapterId) {
        if (!state || state.chapterId !== chapterId) return -1;
        const percentage = calculate(state.element);
        if (percentage < 0 || Math.abs(percentage - state.lastReported) < 0.75) return -1;
        return percentage;
    }

    return { attach, detach, getCurrentPercentage };
})();
