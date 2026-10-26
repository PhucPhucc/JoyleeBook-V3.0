(() => {
    const key = "joyleebook-theme";
    const media = window.matchMedia("(prefers-color-scheme: dark)");
    let preference = "system";
    let receiver;
    try { preference = localStorage.getItem(key) || "system"; } catch { /* Storage may be unavailable. */ }
    const normalize = value => ["light", "dark"].includes(value) ? value : "system";
    const apply = () => {
        preference = normalize(preference);
        const dark = preference === "dark" || (preference === "system" && media.matches);
        document.documentElement.dataset.theme = dark ? "dark" : "light";
        document.documentElement.style.colorScheme = dark ? "dark" : "light";
        return { preference, systemDark: media.matches };
    };
    const notify = () => {
        const state = apply();
        receiver?.invokeMethodAsync("ThemeChanged", state.preference, state.systemDark).catch(() => {});
    };
    media.addEventListener("change", notify);
    window.addEventListener("storage", event => {
        if (event.key === key || event.key === null) { preference = event.newValue || "system"; notify(); }
    });
    window.joyleeTheme = {
        connect: dotnet => { receiver = dotnet; return apply(); },
        set: value => {
            preference = normalize(value);
            try { localStorage.setItem(key, preference); } catch { /* Keep in-memory preference. */ }
            return apply();
        },
        disconnect: () => { receiver = undefined; }
    };
    apply();
})();
