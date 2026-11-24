namespace TripSplit.Models.Interfaces
{
    public interface IGroupMemberRepository
    {
        void AddMember(GroupMember member);
        List<GroupMember> GetActiveMembers(int groupId);
        GroupMember? GetMembership(int groupId, string userId);
        void SaveMember(GroupMember member);
    }
}