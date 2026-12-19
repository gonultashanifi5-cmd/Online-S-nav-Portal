{
    const dialog = document.getElementById("home-tryout");
    const launcher = document.querySelector("[data-tryout-open]");

    if (dialog && launcher && typeof dialog.showModal === "function") {
        const form = dialog.querySelector("[data-tryout-form]");
        const count = dialog.querySelector("[data-tryout-count]");
        const questions = [...dialog.querySelectorAll("[data-tryout-question]")];
        const progress = [...dialog.querySelectorAll(".tryout-progress li")];
        const previous = dialog.querySelector("[data-tryout-back]");
        const skip = dialog.querySelector("[data-tryout-skip]");
        const next = dialog.querySelector("[data-tryout-next]");
        const error = dialog.querySelector("#tryout-error");
        const results = dialog.querySelector("[data-tryout-results]");
        const review = dialog.querySelector("[data-tryout-review]");
        const reviewItem = dialog.querySelector("#tryout-review-item");

        let index = 0;
        let reviewing = false;

        function focusCurrentView() {
            const heading = reviewing ? results.querySelector("h3") : questions[index].querySelector("legend");
            dialog.scrollTop = 0;
            heading.focus({ preventScroll: true });
        }

        function showQuestion(newIndex) {
            index = newIndex;
            reviewing = false;
            form.hidden = false;
            results.hidden = true;
            error.textContent = "";
            count.textContent = "Soru " + (index + 1) + " / " + questions.length;
            for (const [number, question] of questions.entries()) {
                question.hidden = number !== index;
                progress[number].dataset.state = number < index ? "done" : number === index ? "current" : "";
            }
            previous.hidden = index === 0;
            next.textContent = index === questions.length - 1 ? "Sonucu gör" : "Sonraki soru";
            focusCurrentView();
        }

        function showResults() {
            let right = 0;
            let wrong = 0;
            let blank = 0;
            const entries = document.createDocumentFragment();

            for (const question of questions) {
                const selected = question.querySelector("input:checked");
                const correct = question.querySelectorAll("input")[Number(question.dataset.correctOption)];
                const entry = reviewItem.content.cloneNode(true);
                const status = entry.querySelector(".tryout-status");
                const pickedAnswer = entry.querySelector("[data-picked-answer]");
                const rightAnswer = entry.querySelector("[data-right-answer]");

                entry.querySelector("h4").textContent = question.dataset.topicTitle;
                entry.querySelector(".tryout-explanation").textContent = question.dataset.explanation;
                if (!selected) {
                    blank++;
                    status.textContent = "Boş";
                    status.dataset.state = "blank";
                } else if (selected === correct) {
                    right++;
                    status.textContent = "Doğru";
                    status.dataset.state = "correct";
                } else {
                    wrong++;
                    status.textContent = "Yanlış";
                    status.dataset.state = "wrong";
                }

                pickedAnswer.hidden = !selected || selected === correct;
                if (!pickedAnswer.hidden) pickedAnswer.textContent = "Cevabın: " + selected.dataset.optionText;
                rightAnswer.textContent = "Doğru cevap: " + correct.dataset.optionText;
                entries.append(entry);
            }

            review.replaceChildren(entries);
            dialog.querySelector("[data-tryout-score]").textContent = right;
            dialog.querySelector("[data-tryout-breakdown]").textContent = wrong + " yanlış, " + blank + " boş";
            for (const segment of progress) segment.dataset.state = "done";
            count.textContent = questions.length + " soru tamamlandı";
            reviewing = true;
            form.hidden = true;
            results.hidden = false;
            focusCurrentView();
        }

        function advance() {
            if (index < questions.length - 1) showQuestion(index + 1);
            else showResults();
        }

        launcher.hidden = false;
        launcher.addEventListener("click", () => {
            dialog.showModal();
            if (reviewing) focusCurrentView();
            else showQuestion(index);
        });
        dialog.addEventListener("close", () => {
            launcher.textContent = reviewing ? "Deneme sonucunu aç" : "Mini denemeye devam et";
            launcher.focus({ preventScroll: true });
        });
        form.addEventListener("submit", event => {
            event.preventDefault();
            const question = questions[index];
            if (!question.querySelector("input:checked")) {
                error.textContent = "Bir seçenek işaretle veya soruyu boş bırak.";
                question.querySelector("input").focus();
                return;
            }
            advance();
        });
        form.addEventListener("change", () => { error.textContent = ""; });
        previous.addEventListener("click", () => showQuestion(index - 1));
        skip.addEventListener("click", () => {
            const selected = questions[index].querySelector("input:checked");
            if (selected) selected.checked = false;
            advance();
        });
        dialog.querySelector("[data-tryout-restart]").addEventListener("click", () => {
            form.reset();
            showQuestion(0);
        });
    }
}
