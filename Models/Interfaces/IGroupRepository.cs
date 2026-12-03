// IGroupRepository.cs
namespace TripSplit.Models.Interfaces
{
    public interface IGroupRepository : IRepository<Group>
    {
        List<Group> GetGroupsForUser(string userId);
    }
}