function updateHabitStatuses() {
    const now = new Date();
    const year = now.getFullYear();
    const month = String(now.getMonth() + 1).padStart(2, "0");
    const day = String(now.getDate()).padStart(2, "0");
    const today = `${year}-${month}-${day}`;

    document.querySelectorAll("[data-habit-completions]").forEach(badge => {
        const dates = badge.dataset.habitCompletions.split(",");
        const completed = dates.includes(today);

        badge.textContent = completed ? "Completed today" : "Not completed today";
        badge.classList.toggle("text-bg-success", completed);
        badge.classList.toggle("text-bg-light", !completed);
    });
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", updateHabitStatuses);
} else {
    updateHabitStatuses();
}