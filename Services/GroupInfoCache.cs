using Microsoft.Extensions.Caching.Memory;
using TripSplit.Models;
using TripSplit.Models.Interfaces;

namespace TripSplit.Services
{
    public interface IGroupInfoCache
    {
        Group? GetGroup(int id);
        void Remove(int id);
    }

    public class GroupInfoCache : IGroupInfoCache
    {
        private readonly IMemoryCache _cache;
        private readonly IGroupRepository _groups;

        public GroupInfoCache(IMemoryCache cache, IGroupRepository groups)
        {
            _cache = cache;
            _groups = groups;
        }

        // Returns the group from memory; reads the database only on a cache miss
        public Group? GetGroup(int id)
        {
            string key = "group-" + id;

            if (_cache.TryGetValue(key, out Group? group))
            {
                return group;
            }

            group = _groups.GetById(id);

            if (group != null)
            {
                _cache.Set(key, group, TimeSpan.FromMinutes(10));   // expires after 10 minutes
            }
            return group;
        }

        // Call this whenever a group is edited or terminated
        public void Remove(int id)
        {
            _cache.Remove("group-" + id);
        }
    }
}