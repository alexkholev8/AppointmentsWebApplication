async function loadAppointments() {
    try {
        const res = await fetch("Handlers/GetAppointments.ashx");
        const data = await res.json();
        const tbody = document.querySelector("#appointments-table tbody");
        tbody.innerHTML = "";

        data.forEach(app => {
            tbody.innerHTML += `<tr>
                <td>${app.AppId}</td>
                <td>${app.FullName}</td>
                <td>${new Date(app.AppDate).toLocaleString()}</td>
                <td>${app.IsActive}</td>
                <td>${app.DiaryInternalId}</td>
                <td>${app.DiaryInternalName}</td>
                <td>${app.PatientNumber}</td>
                <td>${app.Gender}</td>
                <td>${new Date(app.BirthDate).toLocaleDateString()}</td>
                <td>${app.Phone}</td>
                <td>${app.ClinicInternalIdNumber}</td>
                <td>${app.ClinicInternalIdName}</td>
                <td>${app.ClinicName}</td>
                <td>${app.Age}</td>
            </tr>`;
        });
    } catch (err) {
        document.getElementById("appointments-error").innerHTML =
            `<div class='alert alert-danger'>Error loading appointments records: ${err}</div>`;
    }
}

// --- Loading records from the table Errors ---
async function loadErrors() {
    try {
        const res = await fetch("Handlers/GetErrors.ashx");
        const data = await res.json();
        const tbody = document.querySelector("#errors-table tbody");
        tbody.innerHTML = "";

        data.forEach(err => {
            tbody.innerHTML += `<tr>
                <td>${new Date(err.CreatedAt).toLocaleString()}</td>
                <td>${err.Message}</td>
                <td>${err.AppId}</td>
                <td>${err.PatientNumber}</td>
            </tr>`;
        });
    } catch (err) {
        document.getElementById("errors-error").innerHTML =
            `<div class='alert alert-danger'>Error loading Error Table: ${err}</div>`;
    }
}

// --- Update by clicking the "Update tables" button ---
document.getElementById("refreshButton").addEventListener("click", () => {
    loadAppointments();
    loadErrors();
});

// --- Updating tables on message from test-api window ---
window.addEventListener("message", (event) => {
    if (event.data === "refreshData") {
        loadAppointments();
        loadErrors();
    }
});

// --- Automatic loading when opening a page ---
window.addEventListener("DOMContentLoaded", () => {
    loadAppointments();
    loadErrors();
});