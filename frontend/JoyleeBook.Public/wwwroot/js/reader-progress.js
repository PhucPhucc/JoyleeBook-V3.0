window.joyleeReaderProgress = (() => {
    let state = null;

    function calculate(element) {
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

    function attach(elementId, dotNetReference, initialPercentage) {
        detach();
        const element = document.getElementById(elementId);
        if (!element) return false;

        const current = {
            element,
            dotNetReference,
            lastReported: -1,
            timer: 0,
            onScroll: null,
            onPageHide: null
        };

        const report = () => {
            current.timer = 0;
            const percentage = calculate(element);
            if (Math.abs(percentage - current.lastReported) < 0.75 && percentage < 99) return;
            current.lastReported = percentage;
            dotNetReference.invokeMethodAsync("UpdateReadingProgress", percentage, percentage >= 99)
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
            const percentage = Math.min(100, Math.max(0, Number(initialPercentage) || 0));
            if (percentage > 0) {
                const start = element.getBoundingClientRect().top + window.scrollY;
                const end = Math.max(start, start + element.scrollHeight - window.innerHeight);
                window.scrollTo({ top: start + ((end - start) * percentage / 100), behavior: "auto" });
            }
            current.lastReported = percentage;
        }));

        return true;
    }

    function getCurrentPercentage() {
        return state ? calculate(state.element) : 0;
    }

    return { attach, detach, getCurrentPercentage };
})();
