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