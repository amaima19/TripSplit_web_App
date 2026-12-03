using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using TripSplit.Data;
using TripSplit.Models;
using TripSplit.Models.Interfaces;
using TripSplit.Models.ViewModel;
using TripSplit.Services;
using Microsoft.AspNetCore.SignalR;
using TripSplit.Hubs;

namespace TripSplit.Controllers
{
    [Authorize]
    public class GroupController : Controller
    {
        private readonly IGroupRepository _groups;
        private readonly IGroupMemberRepository _members;
        private readonly IExpenseRepository _expenses;
        private readonly UserManager<ApplicationUser> _users;
        private readonly IUserDirectory _directory;
        private readonly IGroupInfoCache _groupCache;
        private readonly IHubContext<NotificationHub> _hub;
        public GroupController(
            IGroupRepository groups,
            IGroupMemberRepository members,
            IExpenseRepository expenses,
            UserManager<ApplicationUser> users,
             IUserDirectory directory,
             IGroupInfoCache groupCache,
             IHubContext<NotificationHub> hub)
        {
            _groups = groups;
            _members = members;
            _expenses = expenses;
            _users = users;
            _directory = directory;
            _groupCache = groupCache;
            _hub = hub;
        }
        // Gets user names (full name, or email if no name)
        
        private Dictionary<string, string> NamesFor(List<string> ids)
        {
            return _directory.GetNames(ids);
        }
        

        // ---------- My Groups ----------
        public IActionResult Index()
        {
            string uid = _users.GetUserId(User)!;
            List<GroupCardViewModel> cards = new List<GroupCardViewModel>();

            foreach (var group in _groups.GetGroupsForUser(uid))
            {
                List<GroupMember> members = _members.GetActiveMembers(group.Id);

                string role = "Member";
                List<string> otherIds = new List<string>();

                foreach (var member in members)
                {
                    if (member.UserId == uid) role = member.Role;
                    else otherIds.Add(member.UserId);
                }

                Dictionary<string, string> names = NamesFor(otherIds);

                GroupCardViewModel card = new GroupCardViewModel();
                card.Id = group.Id;
                card.Name = group.Name;
                card.Role = role;
                card.MemberNames = names.Count > 0 ? string.Join(", ", names.Values) : "Just you so far";

                cards.Add(card);
            }
            ViewBag.LastGroupId = HttpContext.Session.GetInt32("lastGroupId_" + uid);
            ViewBag.LastGroupName = HttpContext.Session.GetString("lastGroupName_" + uid);
            return View(cards);
        }

        // ---------- Create group ----------
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Create(string groupName, string? description)
        {
            if (string.IsNullOrWhiteSpace(groupName))
            {
                ViewBag.Error = "Please enter a group name.";
                return View();
            }

            string uid = _users.GetUserId(User)!;

            Group group = new Group();
            group.Name = groupName.Trim();
            group.Description = description?.Trim() ?? "";
            group.createdBy = uid;
            group.IsActive = true;

            _groups.Add(group);

            GroupMember member = new GroupMember();
            member.GroupId = group.Id;
            member.UserId = uid;
            member.Role = "Admin";
            member.JoinedAt = DateTime.Now;
            member.IsActive = true;

            _members.AddMember(member);

            TempData["Message"] = "Group created.";
            return RedirectToAction("Details", new { id = group.Id });
        }

        // ---------- Group details ----------
        public IActionResult Details(int id)
        {
            string uid = _users.GetUserId(User)!;

            GroupMember? me = _members.GetMembership(id, uid);
            if (me == null) return NotFound();

            Group? group = _groupCache.GetGroup(id);
            if (group == null || !group.IsActive) return NotFound();

            HttpContext.Session.SetInt32("lastGroupId_" + uid, id);
            HttpContext.Session.SetString("lastGroupName_" + uid, group.Name);

            List<GroupMember> members = _members.GetActiveMembers(id);
            List<Expense> expenses = _expenses.GetByGroup(id);

            List<string> ids = new List<string>();
            foreach (var member in members) ids.Add(member.UserId);
            foreach (var expense in expenses) ids.Add(expense.PaidById);

            Dictionary<string, string> names = NamesFor(ids);

            GroupDetailsViewModel vm = new GroupDetailsViewModel();
            vm.Group = group;
            vm.IsAdmin = me.Role == "Admin";

            foreach (var member in members)
            {
                MemberRow row = new MemberRow();
                row.Name = names.ContainsKey(member.UserId) ? names[member.UserId] : "Unknown";
                row.Role = member.Role;
                vm.Members.Add(row);
            }

            foreach (var expense in expenses)
            {
                ExpenseRow row = new ExpenseRow();
                row.Description = expense.Description;
                row.Amount = expense.Amount;
                row.PaidByName = names.ContainsKey(expense.PaidById) ? names[expense.PaidById] : "Unknown";
                row.Date = expense.Date;
                vm.Expenses.Add(row);
            }

            return View(vm);
        }

        // ---------- Add member (Ajax returns JSON) ----------
        [HttpPost]
        
        public async Task<IActionResult> AddMember(int groupId, string email)
        {
            bool isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest";
            string uid = _users.GetUserId(User)!;

            GroupMember? me = _members.GetMembership(groupId, uid);

            if (me == null || me.Role != "Admin")
            {
                if (isAjax) return Json(new { success = false, message = "Only the admin can add members." });
                return Forbid();
            }

            bool success = false;
            string message;

            var user = string.IsNullOrWhiteSpace(email) ? null : await _users.FindByEmailAsync(email.Trim());

            if (user == null)
            {
                message = "No registered user has that email. Ask your friend to sign up first.";
            }
            else if (_members.GetMembership(groupId, user.Id) != null)
            {
                message = "That person is already in this group.";
            }
            else
            {
                GroupMember member = new GroupMember();
                member.GroupId = groupId;
                member.UserId = user.Id;
                member.Role = "Member";
                member.JoinedAt = DateTime.Now;
                member.IsActive = true;

                _members.AddMember(member);

                string groupName = _groups.GetById(groupId)?.Name ?? "a group";
                await _hub.Clients.User(user.Id)
                    .SendAsync("ReceiveNotification", $"You were added to \"{groupName}\"");
                success = true;
                message = "Member added.";
            }

            if (isAjax) return Json(new { success, message });

            TempData[success ? "Message" : "Error"] = message;
            return RedirectToAction("Details", new { id = groupId });
        }

        // ---------- Member list partial (used by Ajax) ----------
        [HttpGet]
        public IActionResult MemberList(int groupId)
        {
            string uid = _users.GetUserId(User)!;
            if (_members.GetMembership(groupId, uid) == null) return NotFound();

            List<GroupMember> members = _members.GetActiveMembers(groupId);

            List<string> ids = new List<string>();
            foreach (var m in members) ids.Add(m.UserId);

            Dictionary<string, string> names = NamesFor(ids);

            List<MemberRow> rows = new List<MemberRow>();
            foreach (var m in members)
            {
                MemberRow row = new MemberRow();
                row.Name = names.ContainsKey(m.UserId) ? names[m.UserId] : "Unknown";
                row.Role = m.Role;
                rows.Add(row);
            }

            return PartialView("_MemberList", rows);
        }
    }
}