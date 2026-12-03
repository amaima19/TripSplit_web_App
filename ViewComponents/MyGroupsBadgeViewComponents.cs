using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using TripSplit.Models.Interfaces;

namespace TripSplit.ViewComponents
{
    public class MyGroupsBadgeViewComponent : ViewComponent
    {
        private readonly IGroupRepository _groups;

        public MyGroupsBadgeViewComponent(IGroupRepository groups)
        {
            _groups = groups;
        }

        public IViewComponentResult Invoke()
        {
            string? uid = UserClaimsPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int count = uid == null ? 0 : _groups.GetGroupsForUser(uid).Count;

            return View(count);
        }
    }
}