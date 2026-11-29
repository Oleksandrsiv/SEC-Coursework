(() => {
    const questionsContainer = document.getElementById('questions-container');
    const addQuestionBtn = document.getElementById('add-question-btn');

    if (!questionsContainer) return;

    function generateId() {
        return Math.random().toString(36).substring(2, 10);
    }

    function addOption(qId) {
        const container = document.getElementById(`options-${qId}`);
        if (!container) return;

        const optId = generateId();
        const html = `
            <div class="input-group mb-2 shadow-sm option-row" id="opt-${optId}">
                <input type="hidden" name="Questions[${qId}].AnswerOptions.Index" value="${optId}" />
                <div class="input-group-text bg-white">
                    <input class="form-check-input mt-0 border-secondary correct-answer-cb"
                           type="checkbox"
                           name="Questions[${qId}].AnswerOptions[${optId}].IsCorrect"
                           value="true"
                           title="Відмітьте, якщо це правильна відповідь">
                    <input type="hidden" name="Questions[${qId}].AnswerOptions[${optId}].IsCorrect" value="false" />
                </div>
                <input type="text"
                       name="Questions[${qId}].AnswerOptions[${optId}].Text"
                       class="form-control border-secondary"
                       placeholder="Варіант відповіді"
                       required />
                <button class="btn btn-outline-danger remove-option-btn" type="button">X</button>
            </div>`;

        container.insertAdjacentHTML('beforeend', html);
    }

    function addQuestion() {
        const qId = generateId();
        const html = `
            <div class="card border-primary mb-4 shadow-sm question-card" id="q-${qId}">
                <div class="card-header bg-primary text-white d-flex justify-content-between align-items-center">
                    <span class="fw-bold">Нове питання</span>
                    <button type="button" class="btn btn-sm btn-danger remove-question-btn">Видалити питання</button>
                </div>
                <div class="card-body">
                    <input type="hidden" name="Questions.Index" value="${qId}" />
                    <input type="text"
                           name="Questions[${qId}].Text"
                           class="form-control mb-3"
                           placeholder="Текст питання"
                           required />
                    <div class="row mb-3">
                        <div class="col-md-6">
                            <label class="form-label text-muted small">Тип питання</label>
                            <select name="Questions[${qId}].Type" class="form-select question-type-select">
                                <option value="0">Одна правильна відповідь</option>
                                <option value="1">Кілька правильних відповідей</option>
                            </select>
                        </div>
                        <div class="col-md-6">
                            <label class="form-label text-muted small">Бали за питання</label>
                            <input type="number" name="Questions[${qId}].Points" class="form-control" value="1" min="1" required />
                        </div>
                    </div>
                    <h6 class="mt-4 fw-bold">Варіанти відповідей:</h6>
                    <div id="options-${qId}"></div>
                    <button type="button"
                            class="btn btn-sm btn-outline-secondary mt-2 add-option-btn"
                            data-question-id="${qId}">+ Додати варіант</button>
                </div>
            </div>`;

        questionsContainer.insertAdjacentHTML('beforeend', html);
        addOption(qId);
        addOption(qId);
    }

    // Click delegation within the questions container (adding/removing options and questions)
    questionsContainer.addEventListener('click', (e) => {
        const removeQuestionBtn = e.target.closest('.remove-question-btn');
        if (removeQuestionBtn) {
            removeQuestionBtn.closest('.question-card')?.remove();
            return;
        }

        const removeOptionBtn = e.target.closest('.remove-option-btn');
        if (removeOptionBtn) {
            removeOptionBtn.closest('.option-row')?.remove();
            return;
        }

        const addOptionBtn = e.target.closest('.add-option-btn');
        if (addOptionBtn) {
            addOption(addOptionBtn.dataset.questionId);
        }
    });

    // Checkbox logic for Single Choice
    questionsContainer.addEventListener('change', (e) => {
        if (e.target.type === 'checkbox' && e.target.classList.contains('correct-answer-cb')) {
            const questionCard = e.target.closest('.question-card');
            const typeSelect = questionCard?.querySelector('.question-type-select');

            if (typeSelect?.value === '0' && e.target.checked) {
                questionCard.querySelectorAll('.correct-answer-cb').forEach((cb) => {
                    if (cb !== e.target) cb.checked = false;
                });
            }
        }

        if (e.target.classList.contains('question-type-select') && e.target.value === '0') {
            const questionCard = e.target.closest('.question-card');
            const checkedCbs = questionCard?.querySelectorAll('.correct-answer-cb:checked');
            if (checkedCbs && checkedCbs.length > 1) {
                for (let i = 1; i < checkedCbs.length; i++) {
                    checkedCbs[i].checked = false;
                }
            }
        }
    });

    addQuestionBtn?.addEventListener('click', addQuestion);

    if (questionsContainer.querySelectorAll('.question-card').length === 0) {
        addQuestion();
    }
})();