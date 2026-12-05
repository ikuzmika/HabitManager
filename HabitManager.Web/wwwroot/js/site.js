/* =========================================
   Habit completion statuses
   ========================================= */

function updateHabitStatuses() {
    const now = new Date();
    const year = now.getFullYear();
    const month = String(now.getMonth() + 1).padStart(2, "0");
    const day = String(now.getDate()).padStart(2, "0");
    const today = `${year}-${month}-${day}`;

    document.querySelectorAll("[data-habit-completions]").forEach(badge => {
        const dates = badge.dataset.habitCompletions.split(",");
        const completed = dates.includes(today);

        badge.textContent = completed
            ? "Completed today"
            : "Not completed today";

        badge.classList.toggle("text-bg-success", completed);
        badge.classList.toggle("text-bg-light", !completed);
    });
}


/* =========================================
   Appearance settings
   ========================================= */

const allowedThemes = ["light", "dark"];

const allowedAccents = [
    "white",
    "black",
    "purple",
    "emerald",
    "amber"
];

function saveAppearanceSetting(key, value) {
    try {
        localStorage.setItem(key, value);
    } catch {
        // Appearance still works if storage is unavailable.
    }
}

function setTheme(theme) {
    if (!allowedThemes.includes(theme)) {
        return;
    }

    document.documentElement.dataset.bsTheme = theme;

    saveAppearanceSetting("myhabits-theme", theme);

    updateAppearanceControls();
}

function setAccent(accent) {
    if (!allowedAccents.includes(accent)) {
        return;
    }

    document.documentElement.dataset.accent = accent;

    saveAppearanceSetting("myhabits-accent", accent);

    updateAppearanceControls();
}


/* =========================================
   Appearance controls
   ========================================= */

function updateAppearanceControls() {
    const root = document.documentElement;

    const currentTheme = root.dataset.bsTheme;
    const currentAccent = root.dataset.accent;

    const themeToggle = document.getElementById("themeToggle");

    if (themeToggle) {
        themeToggle.textContent = currentTheme === "dark"
            ? "Light mode"
            : "Dark mode";
    }

    document.querySelectorAll("[data-accent-option]").forEach(button => {
        const isSelected =
            button.dataset.accentOption === currentAccent;

        button.setAttribute(
            "aria-pressed",
            String(isSelected)
        );
    });
}

function initializeAppearanceControls() {
    const themeToggle = document.getElementById("themeToggle");

    if (themeToggle) {
        themeToggle.addEventListener("click", () => {
            const currentTheme =
                document.documentElement.dataset.bsTheme;

            const nextTheme = currentTheme === "dark"
                ? "light"
                : "dark";

            setTheme(nextTheme);
        });
    }

    document.querySelectorAll("[data-accent-option]").forEach(button => {
        button.addEventListener("click", () => {
            setAccent(button.dataset.accentOption);
        });
    });

    updateAppearanceControls();
}


/* =========================================
   Initialization
   ========================================= */

function initializePage() {
    updateHabitStatuses();
    initializeAppearanceControls();
}

if (document.readyState === "loading") {
    document.addEventListener(
        "DOMContentLoaded",
        initializePage
    );
} else {
    initializePage();
}