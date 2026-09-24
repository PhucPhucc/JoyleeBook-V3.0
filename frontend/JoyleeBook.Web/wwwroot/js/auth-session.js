window.joyleeAuth = {
    key: "joyleebook.auth.session",

    get() {
        const value = window.sessionStorage.getItem(this.key);
        if (!value) {
            return null;
        }

        try {
            return JSON.parse(value);
        } catch {
            window.sessionStorage.removeItem(this.key);
            return null;
        }
    },

    set(session) {
        window.sessionStorage.setItem(this.key, JSON.stringify(session));
    },

    clear() {
        window.sessionStorage.removeItem(this.key);
    }
};
