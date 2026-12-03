$(document).ready(function () {

    // Add a member without reloading the page
    $("#addMemberForm").on("submit", function (e) {
        e.preventDefault();

        var groupId = $(this).find("input[name='groupId']").val();
        var box = $("#memberMessage");

        // POST: sends email + anti-forgery token, gets JSON back
        $.post("/Group/AddMember", $(this).serialize(), function (result) {

            box.removeClass("d-none alert-success alert-danger")
                .addClass("alert " + (result.success ? "alert-success" : "alert-danger"))
                .text(result.message);

            if (result.success) {
                // GET: asks the server for the member list partial view
                $.get("/Group/MemberList", { groupId: groupId }, function (html) {
                    $("#memberListBox").html(html);
                });
                $("#addMemberForm")[0].reset();
            }
        });
    });

});
// ---------- SignalR notifications ----------
function showToast(message) {
    var item = $("<div class='alert alert-info shadow mb-2'></div>").text(message);
    $("#notificationBox").append(item);
    setTimeout(function () {
        item.fadeOut(400, function () { item.remove(); });
    }, 6000);
}

$(document).ready(function () {

    if (typeof signalR === "undefined" || $("#notificationBox").length === 0) {
        return;   // not logged in, or the library did not load
    }

    var connection = new signalR.HubConnectionBuilder()
        .withUrl("/notificationHub")
        .withAutomaticReconnect()
        .build();

    connection.on("ReceiveNotification", function (message) {
        showToast(message);
    });

    connection.start().then(function () {
        var groupId = $("#currentGroupId").val();
        if (groupId) {
            connection.invoke("JoinGroup", parseInt(groupId));
        }
    }).catch(function (err) {
        console.error(err.toString());
    });
});