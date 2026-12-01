document.addEventListener('DOMContentLoaded', function () {
    const searchInput = document.querySelector('#campaignSearch');
    const resultsContainer = document.querySelector('#campaignResults');
    const searchForm = searchInput ? searchInput.closest('form') : null;

    if (!searchInput || !resultsContainer || !searchForm) {
        return;
    }

    let debounceTimer;

    async function loadResults(name) {
        const url = `/Campaigns?name=${encodeURIComponent(name)}`;

        const response = await fetch(url, {
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        });

        if (response.ok) {
            resultsContainer.innerHTML = await response.text();
        }
    }

    searchInput.addEventListener('input', function () {
        clearTimeout(debounceTimer);
        debounceTimer = setTimeout(function () {
            loadResults(searchInput.value);
        }, 300);
    });

    searchForm.addEventListener('submit', function (event) {
        event.preventDefault();
        loadResults(searchInput.value);
    });
});