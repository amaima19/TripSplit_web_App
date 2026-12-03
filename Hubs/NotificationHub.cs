using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TripSplit.Models.Interfaces;

namespace TripSplit.Hubs
{
    [Authorize]
    public class NotificationHub : Hub
    {
        private readonly IGroupMemberRepository _members;

        public NotificationHub(IGroupMemberRepository members)
        {
            _members = members;
        }

        // The browser calls this when a group page opens
        public async Task JoinGroup(int groupId)
        {
            string? uid = Context.UserIdentifier;

            // Only real members can join a group's room
            if (uid == null || _members.GetMembership(groupId, uid) == null)
            {
                return;
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, "group-" + groupId);
        }
    }
}