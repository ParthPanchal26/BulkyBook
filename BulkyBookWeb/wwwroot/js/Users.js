var usersDataTable;

$(document).ready(function () {
    loadDataTable();
});

function loadDataTable() {
    usersDataTable = $('#tblData').DataTable({
        ajax: '/Admin/User/getall',
        columns: [
            { data: 'applicationUser.name', width: '20%' },
            { data: 'applicationUser.email', width: '20%' },
            { data: 'applicationUser.phoneNumber', width: '20%' },
            {
                data: 'rolesList', width: '10%', "render": function (data) {
                    return `
                        ${data == `Admin`
                            ? `<span class="badge text-bg-success">${data}</span>`
                            : `<span class="badge text-bg-secondary">${data}</span>`
                        }
                    `;
                }
            },
            {
                data: null, width: '30%', "render": function (data, type, { applicationUser: { id, lockoutEnabled, lockoutEnd } }) {
                    console.log(id, lockoutEnabled)
                    return `
                        <div class="d-flex gap-2 justify-content-end">

                            ${lockoutEnd == null || lockoutEnd <= new Date().toISOString().replace("Z", "+00:00")
                            ?
                            `<button onclick="setlock('/admin/user/lockuser?userId=${id}')" class="btn btn-sm bg-danger text-white">
                                    <i class="bi bi-lock-fill"></i> Lock
                                </button>`
                            : `<button onclick="unlock('/admin/user/unlockuser?userId=${id}')" class="btn btn-sm bg-success text-white">
                                    <i class="bi bi-unlock-fill"></i> Unlock
                                </button>`
                        }

                            <a href="/admin/user/rolemanagement?userId=${id}" class="btn btn-sm bg-secondary text-white">
                                <i class="bi bi-file-person"></i> Role
                            </a>
                            <a href="/admin/user/passwordreset?userId=${id}" class="btn btn-sm bg-warning text-black">
                                <i class="bi bi-key-fill"></i> Password
                            </a>
                        </div>
                    `;
                }
            },
        ]
    })
}

function setlock(url) {
    Swal.fire({
        title: "Are you sure?",
        text: "User will not able to sign in!",
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#3085d6",
        cancelButtonColor: "#d33",
        confirmButtonText: "Lock"
    }).then((result) => {
        if (result.isConfirmed) {
            $.ajax({
                url: url,
                type: 'POST',
                success: function (data) {
                    usersDataTable.ajax.reload();
                    Swal.fire({
                        title: "Locked!",
                        text: "User Locked Successfully",
                        icon: "success"
                    })
                }
            })
        }
    });
}
function unlock(url) {
    Swal.fire({
        title: "Want to unlock user?",
        text: "Let user sign in to their account",
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#3085d6",
        cancelButtonColor: "#d33",
        confirmButtonText: "Unlock"
    }).then((result) => {
        if (result.isConfirmed) {
            $.ajax({
                url: url,
                type: 'POST',
                success: function (data) {
                    usersDataTable.ajax.reload();
                    Swal.fire({
                        title: "Unlocked!",
                        text: "User Unlocked Successfully",
                        icon: "success"
                    })
                }
            })
        }
    });
}