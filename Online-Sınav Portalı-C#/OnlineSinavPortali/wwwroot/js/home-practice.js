{
    for (const question of document.querySelectorAll("[data-practice]")) {
        const fieldset = question.querySelector("fieldset");
        const button = question.querySelector("[data-check-answer]");
        const feedback = question.querySelector("[data-answer-feedback]");

        button.hidden = false;
        button.addEventListener("click", () => {
            const answer = fieldset.querySelector("input:checked");
            if (!answer) {
                feedback.dataset.state = "error";
                feedback.textContent = "Önce bir seçenek işaretle.";
                return;
            }

            const correct = answer.value === fieldset.dataset.correctOption;
            feedback.dataset.state = correct ? "correct" : "error";
            feedback.textContent = correct ? "Doğru. " + fieldset.dataset.explanation : "Yanlış cevap. Tekrar deneyebilirsin.";
        });

        fieldset.addEventListener("change", () => { feedback.textContent = ""; });
    }

    function revealQuestion(hash) {
        const target = document.getElementById(hash.slice(1));
        if (target?.matches("[data-practice]")) {
            target.open = true;
            target.scrollIntoView({ block: "start" });
        }
    }

    for (const link of document.querySelectorAll(".home-package a")) {
        link.addEventListener("click", () => revealQuestion(link.hash));
    }

    window.addEventListener("hashchange", () => revealQuestion(location.hash));
    revealQuestion(location.hash);
}
