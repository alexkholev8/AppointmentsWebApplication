function updateResult(message, type = 'info') {
    const resultEl = document.getElementById('result');
    resultEl.className = 'alert alert-' + type;
    resultEl.innerText = message;
}

// Loading a test JSON file
async function fetchTest(file) {
    updateResult(`⏳ Loading data from a test file: ${file}.json ...`, 'info');

    try {
        const res = await fetch(`Handlers/TestFetch.ashx?file=${encodeURIComponent(file)}`);
        const text = await res.text();

        if (!res.ok) {
            updateResult(`❌ Error: ${text}`, 'danger');
            return;
        }

        if (text.startsWith("✔")) {
            updateResult(text, 'success');
            window.opener?.postMessage("refreshData", "*");
        } else {
            updateResult(text, 'warning');
        }
    } catch (err) {
        updateResult('❌ Request Error: ' + err.message, 'danger');
    }
}

// Очистка таблиц
async function clearTables() {
    if (!confirm("Are you sure you want to clear all tables completely? This action is irreversible.")) return;

    updateResult('⏳ Data deletion...', 'info');

    try {
        const res = await fetch('Handlers/ClearTables.ashx');
        const text = await res.text();

        updateResult(text, res.ok ? 'success' : 'danger');
        window.opener?.postMessage("refreshData", "*");
    } catch (err) {
        updateResult('❌ Error while cleaning: ' + err.message, 'danger');
    }
}

// Полный сброс и загрузка демо-данных
async function resetDemo() {
    if (!confirm("Are you sure you want to reset everything and load demo data?")) return;

    updateResult('🔁 Reset to Demo Data...', 'info');

    try {
        let clearRes = await fetch('Handlers/ClearTables.ashx');
        let clearText = await clearRes.text();
        if (!clearRes.ok) throw new Error("Deletion Error: " + clearText);

        let loadRes = await fetch('Handlers/TestFetch.ashx?file=fake_response_success');
        let loadText = await loadRes.text();
        if (!loadRes.ok) throw new Error("Loading Error: " + loadText);

        updateResult("✅ Tables reset and demo data loaded.", 'success');
        window.opener?.postMessage("refreshData", "*");
    } catch (err) {
        updateResult('❌ Reset Error: ' + err.message, 'danger');
    }
}