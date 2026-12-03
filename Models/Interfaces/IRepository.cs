namespace TripSplit.Models.Interfaces
{
    public interface IRepository<T> where T : class
    {
        IEnumerable<T> GetAll();
        T? GetById(int id);
        int Add(T entity);
        void Update(T entity);
        void Delete(int id);
    }
}