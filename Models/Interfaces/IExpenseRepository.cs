// IExpenseRepository.cs
namespace TripSplit.Models.Interfaces
{
    public interface IExpenseRepository : IRepository<Expense>
    {
        List<Expense> GetByGroup(int groupId);
        void Add(Expense expense, List<ExpenseSplit> splits);
    }
}