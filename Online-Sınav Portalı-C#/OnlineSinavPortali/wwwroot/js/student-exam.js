{
    const form = document.getElementById("student-exam");
    const countdown = document.getElementById("exam-countdown");
    const status = document.getElementById("answer-status");
    const completion = document.getElementById("exam-completion");
    const answerCount = document.querySelector("[data-exam-answered]");
    const questionLinks = [...document.querySelectorAll("[data-exam-jump]")];
    const token = form.elements.namedItem("__RequestVerificationToken").value;
    const deadline = performance.now() + Number(countdown.dataset.remainingMs);
    let pending = Promise.resolve();

    function setStatus(message, error = false) {
        status.textContent = message;
        status.classList.toggle("save-error", error);
    }

    function renderCountdown() {
        const seconds = Math.max(0, Math.ceil((deadline - performance.now()) / 1000));
        const hours = Math.floor(seconds / 3600);
        const minutes = Math.floor(seconds / 60) % 60;
        countdown.textContent = [hours, minutes, seconds % 60].map(value => String(value).padStart(2, "0")).join(":");
        countdown.closest(".exam-timing").classList.toggle("is-low", seconds <= 60);
        if (seconds === 0) {
            clearInterval(timer);
            window.location.replace(form.dataset.resultUrl);
        }
    }

    async function saveAnswer(questionId, option) {
        try {
            const body = new URLSearchParams({ __RequestVerificationToken: token, questionId, option });
            const response = await fetch(form.dataset.answerUrl, { method: "POST", body, keepalive: true });
            if (response.status === 410) {
                window.location.replace(form.dataset.resultUrl);
            } else if (response.redirected) {
                window.location.assign(response.url);
            } else if (response.ok) {
                setStatus("Cevap kaydedildi.");
            } else {
                setStatus("Cevap kaydedilemedi. Cevabı tekrar seç.", true);
            }
        } catch {
            setStatus("Cevap kaydedilemedi. Bağlantını kontrol et.", true);
        }
    }

    form.addEventListener("change", event => {
        if (!event.target.matches('input[type="radio"][data-question-id]')) {
            return;
        }

        const { dataset, value } = event.target;
        const questionLink = questionLinks.find(link => link.dataset.examJump === dataset.questionId);
        const answered = value !== "0";
        questionLink.dataset.answered = String(answered);
        questionLink.setAttribute("aria-label", "Soru " + questionLink.textContent.trim() + (answered ? ", cevaplandı" : ", boş"));
        const count = questionLinks.filter(link => link.dataset.answered === "true").length;
        completion.value = count;
        answerCount.textContent = count;
        setStatus("Cevap kaydediliyor.");
        pending = pending.then(() => saveAnswer(dataset.questionId, value));
    });

    const timer = setInterval(renderCountdown, 250);
    renderCountdown();
}
