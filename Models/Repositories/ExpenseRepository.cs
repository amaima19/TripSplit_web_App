// ExpenseRepository.cs
using Dapper;
using TripSplit.Data;
using TripSplit.Models.Interfaces;

namespace TripSplit.Models.Repositories
{
    public class ExpenseRepository : Repository<Expense>, IExpenseRepository
    {
        public ExpenseRepository(DbConnectionFactory factory) : base(factory) { }

        // Saves an expense and its splits together in one transaction
        public void Add(Expense expense, List<ExpenseSplit> splits)
        {
            using var db = _factory.CreateConnection();
            db.Open();
            using var transaction = db.BeginTransaction();

            try
            {
                string expenseSql = @"INSERT INTO Expenses
                    (GroupId, Description, Amount, PaidById, AddedById, [Date])
                    VALUES
                    (@GroupId, @Description, @Amount, @PaidById, @AddedById, @Date);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                expense.ExpenseId = db.ExecuteScalar<int>(expenseSql, expense, transaction);

                string splitSql = @"INSERT INTO ExpenseSplits
                    (ExpenseId, UserId, SharedAmount, CreateAt)
                    VALUES
                    (@ExpenseId, @UserId, @SharedAmount, @CreateAt)";

                foreach (var split in splits)
                {
                    split.ExpenseId = expense.ExpenseId;
                }

                db.Execute(splitSql, splits, transaction);
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public List<Expense> GetByGroup(int groupId)
        {
            using var db = _factory.CreateConnection();

            string sql = @"SELECT * FROM Expenses
                           WHERE GroupId = @GroupId
                           ORDER BY [Date] DESC";

            return db.Query<Expense>(sql, new { GroupId = groupId }).ToList();
        }
    }
}