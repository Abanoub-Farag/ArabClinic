(() => {
    const STORAGE_KEY = "arabclinic-theme";
    const root = document.documentElement;

    const getPreferredTheme = () =>
        localStorage.getItem(STORAGE_KEY) || (window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light");

    const applyTheme = theme => {
        const normalized = theme === "dark" ? "dark" : "light";
        root.dataset.theme = normalized;
        root.dataset.bsTheme = normalized;

        document.querySelectorAll(".theme-toggle i").forEach(icon => {
            icon.className = normalized === "dark" ? "bi bi-sun" : "bi bi-moon-stars";
        });

        document.querySelectorAll("[data-theme-choice]").forEach(button => {
            const isSelected = button.dataset.themeChoice === normalized;
            button.classList.toggle("active", isSelected);
            button.setAttribute("aria-pressed", isSelected ? "true" : "false");
        });
    };

    applyTheme(getPreferredTheme());

    document.addEventListener("click", event => {
        if (!(event.target instanceof Element)) return;

        const choice = event.target.closest("[data-theme-choice]");
        if (choice) {
            const next = choice.dataset.themeChoice === "dark" ? "dark" : "light";
            localStorage.setItem(STORAGE_KEY, next);
            applyTheme(next);
            return;
        }

        if (event.target.closest(".theme-toggle")) {
            const next = root.dataset.theme === "dark" ? "light" : "dark";
            localStorage.setItem(STORAGE_KEY, next);
            applyTheme(next);
        }
    });

    window.addEventListener("storage", event => {
        if (event.key === STORAGE_KEY && event.newValue) {
            applyTheme(event.newValue);
        }
    });
})();
