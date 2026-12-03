// GroupMemberRepository.cs
using Dapper;
using TripSplit.Data;
using TripSplit.Models.Interfaces;

namespace TripSplit.Models.Repositories
{
    public class GroupMemberRepository : Repository<GroupMember>, IGroupMemberRepository
    {
        public GroupMemberRepository(DbConnectionFactory factory) : base(factory) { }

        public void AddMember(GroupMember member)
        {
            Add(member);   // generic Add from the base class
        }

        public List<GroupMember> GetActiveMembers(int groupId)
        {
            using var db = _factory.CreateConnection();

            string sql = @"SELECT * FROM GroupMembers
                           WHERE GroupId = @GroupId AND IsActive = 1";

            return db.Query<GroupMember>(sql, new { GroupId = groupId }).ToList();
        }

        public GroupMember? GetMembership(int groupId, string userId)
        {
            using var db = _factory.CreateConnection();

            string sql = @"SELECT * FROM GroupMembers
                           WHERE GroupId = @GroupId AND UserId = @UserId AND IsActive = 1";

            return db.QueryFirstOrDefault<GroupMember>(sql, new { GroupId = groupId, UserId = userId });
        }
    }
}