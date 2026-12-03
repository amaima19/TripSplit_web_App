using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using TripSplit.Data;

namespace TripSplit.Services
{
    public interface IUserDirectory
    {
        Dictionary<string, string> GetNames(IEnumerable<string> ids);
    }

    public class UserDirectory : IUserDirectory
    {
        private const string CacheKey = "user-names";
        private readonly IMemoryCache _cache;
        private readonly UserManager<ApplicationUser> _users;

        public UserDirectory(IMemoryCache cache, UserManager<ApplicationUser> users)
        {
            _cache = cache;
            _users = users;
        }

        // Reads all users from the database and stores them in the cache
        private Dictionary<string, string> Load()
        {
            Dictionary<string, string> all = new Dictionary<string, string>();

            foreach (var user in _users.Users.ToList())
            {
                all[user.Id] = string.IsNullOrWhiteSpace(user.FullName)
                    ? (user.Email ?? "User")
                    : user.FullName;
            }

            _cache.Set(CacheKey, all, TimeSpan.FromMinutes(30));   // expires after 30 minutes
            return all;
        }

        public Dictionary<string, string> GetNames(IEnumerable<string> ids)
        {
            List<string> idList = ids.Distinct().ToList();

            if (!_cache.TryGetValue(CacheKey, out Dictionary<string, string>? all) || all == null)
            {
                all = Load();                                  // cache empty: load it
            }
            else if (idList.Any(id => !all.ContainsKey(id)))
            {
                all = Load();                                  // unknown id: refresh the cache
            }

            Dictionary<string, string> result = new Dictionary<string, string>();
            foreach (var id in idList)
            {
                if (all.ContainsKey(id)) result[id] = all[id];
            }
            return result;
        }
    }
}