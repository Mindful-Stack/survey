document.addEventListener('DOMContentLoaded', function () {
    const questionList = document.getElementById('questionList');
    if (!questionList) return;

    questionList.addEventListener('click', function (e) {
        if (e.target.closest('.btn-remove-question')) {
            e.target.closest('.question-row').remove();
        }
        if (e.target.closest('.btn-move-up')) {
            const row = e.target.closest('.question-row');
            const prev = row.previousElementSibling;
            if (prev) questionList.insertBefore(row, prev);
        }
        if (e.target.closest('.btn-move-down')) {
            const row = e.target.closest('.question-row');
            const next = row.nextElementSibling;
            if (next) questionList.insertBefore(next, row);
        }
    });

    document.getElementById('btnAddQuestion')?.addEventListener('click', function () {
        const row = document.createElement('div');
        row.className = 'question-row input-group mb-2';
        row.innerHTML =
            '<input type="text" name="Questions" class="form-control" placeholder="Enter question text" />' +
            '<button type="button" class="btn btn-outline-secondary btn-move-up" title="Move up">&uarr;</button>' +
            '<button type="button" class="btn btn-outline-secondary btn-move-down" title="Move down">&darr;</button>' +
            '<button type="button" class="btn btn-outline-danger btn-remove-question" title="Remove">&times;</button>';
        questionList.appendChild(row);
        row.querySelector('input').focus();
    });
});
