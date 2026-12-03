using Dapper;
using TripSplit.Data;
using TripSplit.Models.Interfaces;

namespace TripSplit.Models.Repositories
{
    public class Repository<T> : IRepository<T> where T : class
    {
        protected readonly DbConnectionFactory _factory;
        private readonly string _table;
        private readonly string _key;
        private readonly List<string> _columns;

        public Repository(DbConnectionFactory factory)
        {
            _factory = factory;

            Type type = typeof(T);
            _table = "[" + type.Name + "s]";
            _key = type.GetProperty("Id") != null ? "Id" : type.Name + "Id";

            _columns = type.GetProperties()
                .Where(p => p.Name != _key && IsSimple(p.PropertyType))
                .Select(p => p.Name)
                .ToList();
        }

        private static bool IsSimple(Type t)
        {
            t = Nullable.GetUnderlyingType(t) ?? t;
            return t.IsPrimitive || t == typeof(string) || t == typeof(DateTime) || t == typeof(decimal);
        }

        public IEnumerable<T> GetAll()
        {
            using var db = _factory.CreateConnection();
            return db.Query<T>($"SELECT * FROM {_table}").ToList();
        }

        public T? GetById(int id)
        {
            using var db = _factory.CreateConnection();
            return db.QueryFirstOrDefault<T>(
                $"SELECT * FROM {_table} WHERE [{_key}] = @Id", new { Id = id });
        }

        public int Add(T entity)
        {
            using var db = _factory.CreateConnection();

            string cols = string.Join(", ", _columns.Select(c => $"[{c}]"));
            string vals = string.Join(", ", _columns.Select(c => "@" + c));

            string sql = $@"INSERT INTO {_table} ({cols}) VALUES ({vals});
                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

            int id = db.ExecuteScalar<int>(sql, entity);
            typeof(T).GetProperty(_key)!.SetValue(entity, id);   // put the new id back on the object
            return id;
        }

        public void Update(T entity)
        {
            using var db = _factory.CreateConnection();

            string sets = string.Join(", ", _columns.Select(c => $"[{c}] = @{c}"));
            db.Execute($"UPDATE {_table} SET {sets} WHERE [{_key}] = @{_key}", entity);
        }

        public void Delete(int id)
        {
            using var db = _factory.CreateConnection();
            db.Execute($"DELETE FROM {_table} WHERE [{_key}] = @Id", new { Id = id });
        }
    }
}