(function () {
    const editableSelector = "input, textarea, select, [contenteditable='true']";
    const dailySectionSelector = "[data-worklog-page='daily'] [data-worklog-section]";
    const reportSectionSelector = "[data-worklog-page='reports'] [data-worklog-section]";

    function isEditable(target) {
        return Boolean(target && target.closest && target.closest(editableSelector));
    }

    function focusElement(element) {
        if (!element) {
            return;
        }

        if (typeof element.focus === "function") {
            element.focus({ preventScroll: true });
        }

        if (typeof element.scrollIntoView === "function") {
            element.scrollIntoView({ block: "start", behavior: "smooth" });
        }
    }

    function getSections(selector) {
        return Array.from(document.querySelectorAll(selector)).filter((element) => !element.hasAttribute("hidden"));
    }

    function getCurrentSectionIndex(sections) {
        const activeSection = document.activeElement && document.activeElement.closest ? document.activeElement.closest("[data-worklog-section]") : null;
        if (activeSection) {
            const index = sections.indexOf(activeSection);
            if (index >= 0) {
                return index;
            }
        }

        let bestIndex = 0;
        let bestDistance = Number.POSITIVE_INFINITY;

        for (let index = 0; index < sections.length; index += 1) {
            const distance = Math.abs(sections[index].getBoundingClientRect().top);
            if (distance < bestDistance) {
                bestDistance = distance;
                bestIndex = index;
            }
        }

        return bestIndex;
    }

    function moveBetweenSections(selector, direction) {
        const sections = getSections(selector);
        if (sections.length === 0) {
            return false;
        }

        const currentIndex = getCurrentSectionIndex(sections);
        const nextIndex = Math.max(0, Math.min(sections.length - 1, currentIndex + direction));
        focusElement(sections[nextIndex]);
        return true;
    }

    function focusQuickCapture() {
        const input = document.querySelector("[data-worklog-quick-capture-input='true']");
        focusElement(input);
        if (input) {
            input.setSelectionRange(input.value.length, input.value.length);
        }
        return Boolean(input);
    }

    function cycleQuickCaptureExample() {
        const input = document.querySelector("[data-worklog-quick-capture-input='true']");
        if (!input) {
            return false;
        }

        const examples = (input.dataset.worklogQuickCaptureExamples || "")
            .split("|||")
            .map((value) => value.trim())
            .filter(Boolean);

        if (examples.length === 0) {
            return false;
        }

        const currentIndex = examples.findIndex((example) => example === input.value.trim());
        const nextValue = examples[(currentIndex + 1) % examples.length];

        input.value = nextValue;
        input.dispatchEvent(new Event("input", { bubbles: true }));
        focusElement(input);
        input.setSelectionRange(nextValue.length, nextValue.length);
        return true;
    }

    function commitQuickCapture() {
        const button = document.querySelector("[data-worklog-quick-capture-commit='true']");
        if (!button) {
            return false;
        }

        button.click();
        return true;
    }

    function focusByShortcut(selector) {
        const element = document.querySelector(selector);
        focusElement(element);
        return Boolean(element);
    }

    function clickBySelector(selector) {
        const element = document.querySelector(selector);
        if (!element) {
            return false;
        }

        element.click();
        return true;
    }

    function followLink(selector) {
        return clickBySelector(selector);
    }

    function handleDailyShortcut(event) {
        const key = event.key.toLowerCase();
        const target = event.target;

        if (target && target.matches && target.matches("[data-worklog-quick-capture-input='true']")) {
            if (event.key === "Enter" && !event.shiftKey) {
                event.preventDefault();
                return commitQuickCapture();
            }

            if (event.key === "Escape") {
                event.preventDefault();
                target.blur();
                return true;
            }

            if (event.ctrlKey && event.key === ".") {
                event.preventDefault();
                return cycleQuickCaptureExample();
            }

            return false;
        }

        if (isEditable(target)) {
            return false;
        }

        switch (key) {
            case "j":
                event.preventDefault();
                return moveBetweenSections(dailySectionSelector, 1);
            case "k":
                event.preventDefault();
                return moveBetweenSections(dailySectionSelector, -1);
            case "c":
                event.preventDefault();
                return focusQuickCapture();
            case "m":
                event.preventDefault();
                return focusByShortcut("#worklog-section-migration");
            case "t":
                event.preventDefault();
                return focusByShortcut("#worklog-section-active-work");
            case "r":
                event.preventDefault();
                return followLink("[data-worklog-open-reports='true']");
            default:
                return false;
        }
    }

    function handleReportShortcut(event) {
        const key = event.key.toLowerCase();
        if (isEditable(event.target)) {
            return false;
        }

        switch (key) {
            case "j":
                event.preventDefault();
                return moveBetweenSections(reportSectionSelector, 1);
            case "k":
                event.preventDefault();
                return moveBetweenSections(reportSectionSelector, -1);
            case "1":
                event.preventDefault();
                return clickBySelector("[data-testid='report-range-day']");
            case "2":
                event.preventDefault();
                return clickBySelector("[data-testid='report-range-week']");
            case "3":
                event.preventDefault();
                return clickBySelector("[data-testid='report-range-month']");
            case "p":
                event.preventDefault();
                return cycleProjectFilter();
            case "b":
                event.preventDefault();
                return clickBySelector("#report-billable-toggle");
            case "d":
                event.preventDefault();
                return followLink("[data-worklog-back-daily='true']");
            default:
                return false;
        }
    }

    function handleProjectShortcut(event) {
        const key = event.key.toLowerCase();
        if (isEditable(event.target)) {
            return false;
        }

        switch (key) {
            case "j":
                event.preventDefault();
                return moveBetweenSections("[data-worklog-page='project'] [data-worklog-section]", 1);
            case "k":
                event.preventDefault();
                return moveBetweenSections("[data-worklog-page='project'] [data-worklog-section]", -1);
            case "1":
                event.preventDefault();
                return clickBySelector("[data-testid='project-range-day']");
            case "2":
                event.preventDefault();
                return clickBySelector("[data-testid='project-range-week']");
            case "3":
                event.preventDefault();
                return clickBySelector("[data-testid='project-range-month']");
            case "d":
                event.preventDefault();
                return followLink("[data-worklog-back-daily='true']");
            default:
                return false;
        }
    }

    function cycleProjectFilter() {
        const group = document.querySelector("[aria-label='Project filters']");
        if (!group) {
            return false;
        }

        const buttons = Array.from(group.querySelectorAll("button")).filter((button) => button.id !== "report-billable-toggle");
        if (buttons.length === 0) {
            return false;
        }

        const currentIndex = buttons.findIndex((button) => button.className.includes("ink-button--primary"));
        const nextButton = buttons[(currentIndex + 1) % buttons.length];
        nextButton.click();
        return true;
    }

    document.addEventListener("keydown", (event) => {
        const page = document.querySelector("[data-worklog-page]")?.dataset.worklogPage;
        if (page === "daily") {
            handleDailyShortcut(event);
            return;
        }

        if (page === "reports") {
            handleReportShortcut(event);
            return;
        }

        if (page === "project") {
            handleProjectShortcut(event);
        }
    });
})();