const userTable = document.getElementById("user-table");
const selectAll = document.getElementById("select-all");

const state = {page: 1, pageSize: 12, totalPages: 1, sortBy: 'email', sortOrder: 'asc', filter: ''};
let rows = [];

async function getUsers() {
    const params = new URLSearchParams({
        page: String(state.page),
        pageSize: String(state.pageSize),
        sortBy: state.sortBy,
        sortOrder: state.sortOrder,
        filter: state.filter
    });

    const response = await fetch(`/api/users/get?${params}`);

    if (response.redirected) {
        window.location.reload();
    }

    let data = await response.json();

    state.page = data.page;
    state.pageSize = data.pageSize;
    state.totalPages = data.totalPages;
    document.getElementById("pg-e").textContent = data.totalPages;
    changePage(0, false);

    document.getElementById("rows").max = data.totalCount;
    document.getElementById("rows-s").textContent = (state.page - 1) * state.pageSize + 1;
    document.getElementById("rows-e").textContent = state.page===state.totalPages ? data.totalCount : state.page * state.pageSize;
    document.getElementById("rows-all").textContent = data.totalCount;

    userTable.getElementsByTagName('tbody').item(0).innerHTML = '';
    rows = [];
    selectAll.checked = false;

    data.users.forEach(user => {
        const firstName = user.firstName;
        const lastName = user.lastName;
        const email = user.email;
        const isActive = user.isActive;
        const isVerified = user.isVerified;
        const status = isActive ? (isVerified ? "Active" : "Unverified") : "Blocked";

        const timeOfRegister = new Date(user.timeOfRegister);
        const joinedDate = timeOfRegister.toDateString();
        const joinedTime = timeOfRegister.toLocaleTimeString();

        const timeOfLastActivity = new Date(user.timeOfLastActivity);
        const lastActivityTime = timeElapsed(timeOfLastActivity);

        const newRow = userTable.getElementsByTagName('tbody').item(0).insertRow();
        rows.push(newRow);

        if (!isActive) {
            newRow.classList.add('text-gray-400');
        }

        const firstNameCell = newRow.insertCell(0);
        const lastNameCell = newRow.insertCell(1);
        const emailCell = newRow.insertCell(2);
        const statusCell = newRow.insertCell(3);
        const joinedDateCell = newRow.insertCell(4);
        const lastActivityTimeCell = newRow.insertCell(5);

        firstNameCell.className = "border-b-2 border-b-gray-100 py-2 px-4";
        lastNameCell.className = "border-t-0 border-2 border-gray-100 px-4 py-2";
        emailCell.className = "border-t-0 border-2 border-gray-100 px-4 py-2";
        statusCell.className = "border-t-0 border-2 border-gray-100 px-4 py-2";
        joinedDateCell.className = "border-t-0 border-2 border-gray-100 px-4 py-2";
        lastActivityTimeCell.className = "border-t-0 border-2 border-gray-100 px-4 py-2";

        firstNameCell.innerHTML = '<input class="size-5 outline-hidden checked:accent-violet-600 mr-2" type="checkbox" name="select-all">' + firstName;
        lastNameCell.textContent = lastName;
        emailCell.textContent = email;
        statusCell.textContent = status;
        joinedDateCell.textContent = joinedDate + ", " + joinedTime;
        lastActivityTimeCell.textContent = lastActivityTime;
    });
}

function sortBy(arg) {
    state.sortBy = arg;
    document.getElementById('dropdown').style.display='none';
    getUsers();
}

function switchSortOrder(event) {
    state.sortOrder = state.sortOrder === "asc" ? "desc" : "asc";
    const target = event.target;
    let svg;
    if (target.tagName === "svg") {
        svg = target;
    } else if (target.tagName === "path") {
        svg = target.parentElement;
    } else {
        svg = target.getElementsByTagName('svg').item(0);
    }
    
    if (state.sortOrder === "asc") {
        svg.innerHTML = '<path fill-rule="evenodd" d="M10.082 5.629 9.664 7H8.598l1.789-5.332h1.234L13.402 7h-1.12l-.419-1.371zm1.57-.785L11 2.687h-.047l-.652 2.157z"/> <path d="M12.96 14H9.028v-.691l2.579-3.72v-.054H9.098v-.867h3.785v.691l-2.567 3.72v.054h2.645zM4.5 2.5a.5.5 0 0 0-1 0v9.793l-1.146-1.147a.5.5 0 0 0-.708.708l2 1.999.007.007a.497.497 0 0 0 .7-.006l2-2a.5.5 0 0 0-.707-.708L4.5 12.293z"/>';
    } else {
        svg.innerHTML = '<path fill-rule="evenodd" d="M10.082 5.629 9.664 7H8.598l1.789-5.332h1.234L13.402 7h-1.12l-.419-1.371zm1.57-.785L11 2.687h-.047l-.652 2.157z"/> <path d="M12.96 14H9.028v-.691l2.579-3.72v-.054H9.098v-.867h3.785v.691l-2.567 3.72v.054h2.645zm-8.46-.5a.5.5 0 0 1-1 0V3.707L2.354 4.854a.5.5 0 1 1-.708-.708l2-1.999.007-.007a.5.5 0 0 1 .7.006l2 2a.5.5 0 1 1-.707.708L4.5 3.707z"/> ';
    }
    
    getUsers();
}

function changePage(arg, updateUsers = true) {
    let nextPage;
    if (arg === 's') {
        nextPage = 1;
    } else if (arg === 'e') {
        nextPage = state.totalPages;
    } else {
        nextPage = state.page + arg;

        if (nextPage <= 0 || nextPage > state.totalPages) return;
    }

    let pgS = document.getElementById("pg-s");
    let pgL = document.getElementById("pg-l");
    let pgR = document.getElementById("pg-r");
    let pgE = document.getElementById("pg-e");

    let pgInputL = document.getElementById("pg-input-l");
    let pgInputR = document.getElementById("pg-input-r");

    if (nextPage === 1) {
        pgS.style.display = "none";
        pgL.style.display = "none";

        pgInputL.style.display = "none"
    } else if (nextPage <= 2) {
        pgS.style.display = "";
        pgL.style.display = "none";

        pgInputL.style.display = "none"
    } else if (nextPage <= 3) {
        pgS.style.display = "";
        pgL.style.display = "";

        pgInputL.style.display = "none"
    } else {
        pgS.style.display = "";
        pgL.style.display = "";

        pgInputL.style.display = ""
    }

    if (nextPage === state.totalPages) {
        pgE.style.display = "none";
        pgR.style.display = "none";

        pgInputR.style.display = "none"
    } else if (nextPage >= state.totalPages - 1) {
        pgE.style.display = "";
        pgR.style.display = "none";

        pgInputR.style.display = "none"
    } else if (nextPage >= state.totalPages - 2) {
        pgE.style.display = "";
        pgR.style.display = "";

        pgInputR.style.display = "none"
    } else {
        pgE.style.display = "";
        pgR.style.display = "";

        pgInputR.style.display = ""
    }

    state.page = nextPage;

    document.getElementById("pg-l").textContent = state.page - 1;
    document.getElementById("pg-c").textContent = state.page;
    document.getElementById("pg-r").textContent = state.page + 1;

    if (updateUsers) getUsers();
}

document.querySelectorAll('input[name="pageInput"]').forEach(
    element => element.addEventListener('change', (event) => {
        const page = event.target.value;
        event.target.value = "";
        console.log(page - state.page);
        changePage(page - state.page);
    }));

function timeElapsed(isoDateString) {
    const past = new Date(isoDateString);
    const now = new Date();
    const seconds = Math.floor((now - past) / 1000);

    if (seconds < 0) return "just now";

    const intervals = [
        {label: 'year', seconds: 31536000},
        {label: 'month', seconds: 2592000},
        {label: 'day', seconds: 86400},
        {label: 'hour', seconds: 3600},
        {label: 'minute', seconds: 60},
        {label: 'second', seconds: 1}
    ];

    const rtf = new Intl.RelativeTimeFormat('en', {numeric: 'auto'});

    for (const interval of intervals) {
        const count = Math.floor(seconds / interval.seconds);
        if (count >= 1) {
            return rtf.format(-count, interval.label);
        }
    }

    return 'just now';
}

async function blockUsers() {
    let emails = getCheckedEmails();
    let emailCount = emails.length;
    
    if (emailCount<=0) {
        warningMessage("Please select users to block.");
        return;
    }

    const res = await fetch('api/users/block', {
        method: 'PUT',
        headers: {"Content-Type": "application/json"},
        credentials: 'same-origin',
        body: JSON.stringify(emails)
    })

    if (!res.ok) {
        errorMessage("Something went wrong while blocking users.");
        throw new Error(res.statusText);
    } else {
        successMessage(`${emailCount} users blocked.`);
        getUsers();
    }
}

async function unBlockUsers() {
    let emails = getCheckedEmails();
    let emailCount = emails.length;

    if (emailCount<=0) {
        warningMessage("Please select users to unblock.");
        return;
    }

    const res = await fetch('api/users/unBlock', {
        method: 'PUT',
        headers: {"Content-Type": "application/json"},
        credentials: 'same-origin',
        body: JSON.stringify(emails)
    })

    if (!res.ok) {
        errorMessage("Something went wrong while unblocking users.");
        throw new Error(res.statusText);
    } else {
        successMessage(`${emailCount} users unblocked.`);
        getUsers();
    }
}

async function removeUsers() {
    let emails = getCheckedEmails();
    let emailCount = emails.length;

    if (emailCount<=0) {
        warningMessage("Please select users to remove.");
        return;
    }
    
    const res = await fetch('api/users/remove', {
        method: 'DELETE',
        headers: {"Content-Type": "application/json"},
        credentials: 'same-origin',
        body: JSON.stringify(emails)
    })

    if (!res.ok) {
        errorMessage("Something went wrong while removing users.");
        throw new Error(res.statusText);
    } else {
        successMessage(`${emailCount} users removed.`);
        getUsers();
    }
}

async function removeUnverifiedUsers() {
    document.getElementById('warning').style.display = '';
    
    const res = await fetch('api/users/removeUnverified', {
        method: 'DELETE',
        headers: {"Content-Type": "application/json"},
        credentials: 'same-origin',
        body: JSON.stringify({})
    })

    if (!res.ok) {
        errorMessage("Something went wrong while removing unverified users.");
        throw new Error(res.statusText);
    } else {
        let data = await res.json();
        successMessage(`${data.count} unverified users removed.`);
        getUsers();
    }
}

function getCheckedEmails() {
    let checkedRows = rows.filter(u => u.querySelector('input[type="checkbox"]').checked);
    let emails = checkedRows.map(tr => tr.cells[2]?.textContent.trim());
    return emails;
}


function successMessage(msg) {
    const div = document.createElement('div');
    div.classList = "flex flex-col border-2 bg-green-200 border-green-300 px-4 py-2 rounded-xl w-full";
    
    const successSpan = document.createElement("span");
    successSpan.classList = "text-2xl font-semibold";
    successSpan.innerText = "Success!";
    div.appendChild(successSpan);
    
    const textSpan = document.createElement("span");
    textSpan.classList = "block wrap-break-word";
    textSpan.innerText = msg;
    div.appendChild(textSpan);
    
    document.getElementById("info").prepend(div);

    setTimeout(() => {
        div.remove();
    }, 3000);
}

function warningMessage(msg) {
    const div = document.createElement('div');
    div.classList = "flex flex-col border-2 bg-amber-200 border-amber-300 px-4 py-2 rounded-xl w-full";

    const warningSpan = document.createElement("span");
    warningSpan.classList = "text-2xl font-semibold";
    warningSpan.innerText = "Warning!";
    div.appendChild(warningSpan);

    const textSpan = document.createElement("span");
    textSpan.classList = "block wrap-break-word";
    textSpan.innerText = msg;
    div.appendChild(textSpan);

    document.getElementById("info").prepend(div);

    setTimeout(() => {
        div.remove();
    }, 3000);
}

function errorMessage(msg) {
    const div = document.createElement('div');
    div.classList = "flex flex-col border-2 bg-red-200 border-red-300 px-4 py-2 rounded-xl w-full";

    const warningSpan = document.createElement("span");
    warningSpan.classList = "text-2xl font-semibold";
    warningSpan.innerText = "Error!";
    div.appendChild(warningSpan);

    const textSpan = document.createElement("span");
    textSpan.classList = "block wrap-break-word";
    textSpan.innerText = msg;
    div.appendChild(textSpan);

    document.getElementById("info").prepend(div);

    setTimeout(() => {
        div.remove();
    }, 3000);
}

function infoMessage(msg) {
    const div = document.createElement('div');
    div.classList = "flex flex-col border-2 bg-blue-200 border-blue-300 px-4 py-2 rounded-xl w-full";

    const warningSpan = document.createElement("span");
    warningSpan.classList = "text-2xl font-semibold";
    warningSpan.innerText = "Info";
    div.appendChild(warningSpan);

    const textSpan = document.createElement("span");
    textSpan.classList = "block wrap-break-word";
    textSpan.innerText = msg;
    div.appendChild(textSpan);

    document.getElementById("info").prepend(div);

    setTimeout(() => {
        div.remove();
    }, 3000);
}


selectAll.addEventListener("change", (event) => {
    userTable.querySelectorAll('input[type="checkbox"]').forEach(element => {
        element.checked = selectAll.checked;
    });
});

document.getElementById("rows").addEventListener("change", (event) => {
    state.pageSize = event.target.value;
    state.page = 1;
    getUsers();
});

document.getElementById("search").addEventListener("change", (event) => {
    state.filter = event.target.value;
    getUsers();
});

document.addEventListener("DOMContentLoaded", () => {
    const url = new URL(window.location.href);
    const params = url.searchParams;

    if (params.get("verified")) {
        infoMessage("Your Account was verified!");

        params.delete("verified");

        window.history.replaceState({}, document.title, url.toString());
    }
});

async function logout() {
    await fetch('auth/logout', {
        method: 'POST',
        headers: {"Content-Type": "application/json"},
        credentials: 'same-origin',
        body: JSON.stringify({})
    });
    window.location.reload();
}

getUsers();