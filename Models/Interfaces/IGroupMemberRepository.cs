// IGroupMemberRepository.cs
namespace TripSplit.Models.Interfaces
{
    public interface IGroupMemberRepository : IRepository<GroupMember>
    {
        void AddMember(GroupMember member);
        List<GroupMember> GetActiveMembers(int groupId);
        GroupMember? GetMembership(int groupId, string userId);
    }
}