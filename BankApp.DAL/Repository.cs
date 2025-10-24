using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Validation;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BankApp.DAL
{
    public interface IRepository<T> where T : class
    {
        IEnumerable<T> GetAll();
        T GetById(object id);
        void Insert(T entity);
        void Update(T entity);
        void Delete(object id);
        void Save();
    }

    public class Repository<T> : IRepository<T> where T : class
    {
        private readonly BankDBEntities1 context;
        private readonly DbSet<T> dbSet;

        public Repository()
        {
            context = new BankDBEntities1();
            dbSet = context.Set<T>();
        }

        public IEnumerable<T> GetAll() => dbSet.ToList();
        public T GetById(object id) => dbSet.Find(id);
        public void Insert(T entity) => dbSet.Add(entity);
        public void Update(T entity) => context.Entry(entity).State = EntityState.Modified;
        public void Delete(object id)
        {
            var entity = dbSet.Find(id);
            dbSet.Remove(entity);
        }
        public void Save()
        {
            try
            {
                context.SaveChanges();
            }
            catch (DbEntityValidationException ex)
            {
                
                var errorMessages = ex.EntityValidationErrors
                    .SelectMany(eve => eve.ValidationErrors
                        .Select(ve => $"Entity: {eve.Entry.Entity.GetType().Name}, Property: {ve.PropertyName}, Error: {ve.ErrorMessage}"));

                var fullErrorMessage = string.Join("; ", errorMessages);

                
                throw new DbEntityValidationException(fullErrorMessage, ex);
            }
        }
    }
}
