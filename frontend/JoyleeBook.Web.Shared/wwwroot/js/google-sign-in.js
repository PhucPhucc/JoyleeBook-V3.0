window.joyleeGoogle = {
    scriptUrl: "https://accounts.google.com/gsi/client",
    loading: null,

    load() {
        if (window.google?.accounts?.id) {
            return Promise.resolve();
        }

        if (!this.loading) {
            this.loading = new Promise((resolve, reject) => {
                const script = document.createElement("script");
                script.src = this.scriptUrl;
                script.async = true;
                script.defer = true;
                script.onload = () => resolve();
                script.onerror = () => {
                    this.loading = null;
                    script.remove();
                    reject(new Error("Google Identity Services could not be loaded."));
                };
                document.head.appendChild(script);
            });
        }

        return this.loading;
    },

    async render(element, clientId, dotNetReference, locale) {
        await this.load();
        if (!element || !element.isConnected) {
            return;
        }

        window.google.accounts.id.initialize({
            client_id: clientId,
            callback: response => dotNetReference.invokeMethodAsync("OnGoogleCredentialAsync", response.credential),
            ux_mode: "popup",
            cancel_on_tap_outside: true
        });

        const width = Math.min(400, Math.max(200, Math.floor(element.getBoundingClientRect().width)));
        element.replaceChildren();
        window.google.accounts.id.renderButton(element, {
            type: "standard",
            theme: document.documentElement.dataset.theme === "dark" ? "filled_black" : "outline",
            size: "large",
            text: "signin_with",
            shape: "rectangular",
            logo_alignment: "center",
            width,
            locale
        });
    }
};
