// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
document.addEventListener("DOMContentLoaded", function () {
    // 1. Show / Hide Password toggles
    document.querySelectorAll("[data-pw-toggle]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const targetId = btn.getAttribute("data-pw-toggle");
            const input = document.getElementById(targetId);
            if (!input) return;

            const isHidden = input.type === "password";
            input.type = isHidden ? "text" : "password";

            const label = btn.querySelector(".lfs-pw-toggle-text");
            if (label) {
                label.textContent = isHidden ? "Hide Password" : "Show Password";
            }
        });
    });

    // 2. Live Password Requirement Checklist (Register & Register Store)
    document.querySelectorAll("[data-pw-validate]").forEach(function (input) {
        const checklistId = input.getAttribute("data-pw-validate");
        const checklist = document.getElementById(checklistId);
        if (!checklist) return;

        const rules = {
            length: (val) => val.length >= 8,
            upper: (val) => /[A-Z]/.test(val),
            lower: (val) => /[a-z]/.test(val),
            number: (val) => /[0-9]/.test(val),
            special: (val) => /[^A-Za-z0-9]/.test(val)
        };

        function evaluatePassword() {
            const val = input.value || "";
            let allMet = true;

            Object.keys(rules).forEach(function (key) {
                const item = checklist.querySelector(`[data-rule="${key}"]`);
                if (!item) return;

                const passed = rules[key](val);
                if (!passed) allMet = false;

                item.classList.toggle("met", passed);
                const icon = item.querySelector(".lfs-pw-icon");
                if (icon) {
                    icon.textContent = passed ? "✓" : "•";
                }
            });

            input.classList.toggle("is-valid-pw", val.length > 0 && allMet);
        }

        input.addEventListener("input", evaluatePassword);
        evaluatePassword();
    });
});

// Opening Hours: Auto-hide time dropdowns when Closed is checked
document.querySelectorAll(".lfs-hour-row").forEach(function (row) {
    const toggle = row.querySelector(".lfs-closed-toggle");
    const timesWrap = row.querySelector(".lfs-hour-times");
    if (!toggle || !timesWrap) return;

    function syncVisibility() {
        timesWrap.classList.toggle("d-none", toggle.checked);
    }

    toggle.addEventListener("change", syncVisibility);
    syncVisibility();
});

// Opening Hours: Quick Apply (Weekdays / All Days)
function applyQuickHours(weekdaysOnly) {
    const openVal = document.getElementById("quickOpenTime")?.value || "";
    const closeVal = document.getElementById("quickCloseTime")?.value || "";
    const weekdays = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "1", "2", "3", "4", "5"];

    document.querySelectorAll(".lfs-hour-row").forEach(function (row) {
        const day = row.getAttribute("data-day") || "";
        if (weekdaysOnly && !weekdays.includes(day)) return;

        const toggle = row.querySelector(".lfs-closed-toggle");
        const timesWrap = row.querySelector(".lfs-hour-times");
        const openSelect = row.querySelector(".lfs-open-select");
        const closeSelect = row.querySelector(".lfs-close-select");

        if (toggle) toggle.checked = false;
        if (timesWrap) timesWrap.classList.remove("d-none");
        if (openSelect) openSelect.value = openVal;
        if (closeSelect) closeSelect.value = closeVal;
    });
}

document.getElementById("btnApplyWeekdays")?.addEventListener("click", function () {
    applyQuickHours(true);
});

document.getElementById("btnApplyAll")?.addEventListener("click", function () {
    applyQuickHours(false);
});

document.getElementById("btnResetHours")?.addEventListener("click", function () {
    document.querySelectorAll(".lfs-hour-row").forEach(function (row) {
        const toggle = row.querySelector(".lfs-closed-toggle");
        const timesWrap = row.querySelector(".lfs-hour-times");
        const openSelect = row.querySelector(".lfs-open-select");
        const closeSelect = row.querySelector(".lfs-close-select");

        if (toggle) toggle.checked = true;
        if (timesWrap) timesWrap.classList.add("d-none");
        if (openSelect) openSelect.value = "";
        if (closeSelect) closeSelect.value = "";
    });
});

// Opening Hours: Auto-hide and clear time dropdowns when Closed is checked
document.querySelectorAll(".lfs-hour-row").forEach(function (row) {
    const toggle = row.querySelector(".lfs-closed-toggle");
    const timesWrap = row.querySelector(".lfs-hour-times");
    const openSelect = row.querySelector(".lfs-open-select");
    const closeSelect = row.querySelector(".lfs-close-select");
    if (!toggle || !timesWrap) return;

    function syncVisibility() {
        const isClosed = toggle.checked;
        timesWrap.classList.toggle("d-none", isClosed);
        if (isClosed) {
            if (openSelect) openSelect.value = "";
            if (closeSelect) closeSelect.value = "";
        }
    }

    toggle.addEventListener("change", syncVisibility);
    syncVisibility();
});