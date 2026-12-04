/**
 * 依查詢方式調整查詢值的標籤、提示與長度限制，維持輸入欄位和標籤的關聯。
 */
function configureMilestonesQueryField() {
    const form = document.getElementById("milestones-query-form");
    if (!form) {
        return;
    }

    const mode = form.elements.namedItem("QueryMode");
    const value = form.elements.namedItem("QueryValue");
    const label = form.querySelector('label[for="QueryValue"]');

    mode.addEventListener("change", () => {
        const prefix = mode.value === form.dataset.entityIdMode ? "entityId" : "businessKey";
        label.textContent = form.dataset[prefix + "Label"];
        value.placeholder = form.dataset[prefix + "Placeholder"];
        value.maxLength = Number(form.dataset[prefix + "MaxLength"]);
    });
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", configureMilestonesQueryField);
} else {
    configureMilestonesQueryField();
}
