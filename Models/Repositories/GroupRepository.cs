// GroupRepository.cs
using Dapper;
using TripSplit.Data;
using TripSplit.Models.Interfaces;

namespace TripSplit.Models.Repositories
{
    public class GroupRepository : Repository<Group>, IGroupRepository
    {
        public GroupRepository(DbConnectionFactory factory) : base(factory) { }

        public List<Group> GetGroupsForUser(string userId)
        {
            using var db = _factory.CreateConnection();

            string sql = @"SELECT g.*
                           FROM Groups g
                           INNER JOIN GroupMembers m ON g.Id = m.GroupId
                           WHERE m.UserId = @UserId
                           AND m.IsActive = 1
                           AND g.IsActive = 1";

            return db.Query<Group>(sql, new { UserId = userId }).ToList();
        }
    }
}