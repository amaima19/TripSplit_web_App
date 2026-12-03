using Microsoft.AspNetCore.Mvc;
using TripSplit.Models.Interfaces;
using TripSplit.Models.ViewModel;

namespace TripSplit.ViewComponents
{
    public class GroupSummaryViewComponent : ViewComponent
    {
        private readonly IGroupMemberRepository _members;
        private readonly IExpenseRepository _expenses;

        public GroupSummaryViewComponent(IGroupMemberRepository members, IExpenseRepository expenses)
        {
            _members = members;
            _expenses = expenses;
        }

        public IViewComponentResult Invoke(int groupId)
        {
            var members = _members.GetActiveMembers(groupId);
            var expenses = _expenses.GetByGroup(groupId);

            GroupSummaryViewModel vm = new GroupSummaryViewModel();
            vm.MemberCount = members.Count;
            vm.ExpenseCount = expenses.Count;
            vm.TotalSpent = expenses.Sum(e => e.Amount);

            return View(vm);
        }
    }
}