// ✅ test-api.js
async function fetchTest(file) {
    const resultEl = document.getElementById('result');
    resultEl.className = 'alert alert-info';
    resultEl.innerText = `⏳ Data load from file: ${file}.json ...`;

    try {
        const res = await fetch(`Handlers/TestFetch.ashx?file=${encodeURIComponent(file)}`);
        const text = await res.text();

        if (!res.ok) {
            resultEl.className = 'alert alert-danger';
            resultEl.innerText = `❌ Error: ${text}`;
            return;
        }

        if (text.startsWith("✔")) {
            resultEl.className = 'alert alert-success';
            resultEl.innerText = text;

            // Try to open index.html if not already open
            if (window.opener) {
                window.opener.postMessage("refreshData", "*");
            } else {
                window.open("index.html", "_blank");
            }
        } else {
            resultEl.className = 'alert alert-warning';
            resultEl.innerText = text;
        }
    } catch (err) {
        resultEl.className = 'alert alert-danger';
        resultEl.innerText = '❌ Request exception: ' + err;
    }
}

async function clearTables() {
    if (!confirm("Are you sure you want to clear all tables completely? This action is irreversible.")) {
        return;
    }

    const resultEl = document.getElementById('result');
    resultEl.className = 'alert alert-info';
    resultEl.innerText = 'Data deletion...';

    try {
        const res = await fetch('Handlers/ClearTables.ashx');
        const text = await res.text();

        resultEl.className = res.ok ? 'alert alert-success' : 'alert alert-danger';
        resultEl.innerText = text;

        if (window.opener) {
            window.opener.postMessage("refreshData", "*");
        }
    } catch (err) {
        resultEl.className = 'alert alert-danger';
        resultEl.innerText = 'Error while cleaning: ' + err;
    }
}

async function resetDemo() {
    if (!confirm("Are you sure you want to reset everything and load demo data?")) {
        return;
    }

    const resultEl = document.getElementById('result');
    resultEl.className = 'alert alert-info';
    resultEl.innerText = 'Reset to Demo Data...';

    try {
        const clearRes = await fetch('Handlers/ClearTables.ashx');
        const clearText = await clearRes.text();
        if (!clearRes.ok) throw new Error("Error while cleaning: " + clearText);

        const loadRes = await fetch('Handlers/TestFetch.ashx?file=fake_response_success');
        const loadText = await loadRes.text();
        if (!loadRes.ok) throw new Error("Error while loading: " + loadText);

        resultEl.className = 'alert alert-success';
        resultEl.innerText = "✅ The tables are reset and filled with demo data.";

        if (window.opener) {
            window.opener.postMessage("refreshData", "*");
        } else {
            window.open("index.html", "_blank");
        }
    } catch (err) {
        resultEl.className = 'alert alert-danger';
        resultEl.innerText = 'Reset Error: ' + err.message;
    }
}