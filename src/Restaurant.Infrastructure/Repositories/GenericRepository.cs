using System.Linq.Expressions;                          // عشان Expression<Func<...>>
using Microsoft.EntityFrameworkCore;                    // عشان DbSet وToListAsync وInclude
using Restaurant.Application.Interfaces.Repositories;   // عشان IGenericRepository
using Restaurant.Domain.Common;                         // عشان BaseEntity
using Restaurant.Infrastructure.Data;                   // عشان AppDbContext

namespace Restaurant.Infrastructure.Repositories; // مساحة اسم الـ Repositories

// بننفذ العقد IGenericRepository اللي اتعرّف في Application
public class GenericRepository<T> : IGenericRepository<T> where T : BaseEntity
{
    private readonly AppDbContext _context; // الـ DbContext اللي بنتعامل بيه
    private readonly DbSet<T> _set;         // الجدول الخاص بالنوع T

    public GenericRepository(AppDbContext context) // الـ Context بييجي من الـ Dependency Injection أو من UnitOfWork
    {
        _context = context;       // نخزن الـ Context
        _set = context.Set<T>();  // نجيب الجدول المناسب للنوع T
    }

    // ميثود مساعدة: بتبني استعلام وتضيفله كل الـ Includes المطلوبة
    private IQueryable<T> BuildQuery(Expression<Func<T, object>>[] includes)
    {
        IQueryable<T> query = _set;           // نبدأ من الجدول
        foreach (var include in includes)     // لكل علاقة مطلوبة
        {
            query = query.Include(include);   // نحملها مع السجل
        }
        return query;                         // نرجع الاستعلام جاهز
    }

    // بنستخدم FirstOrDefaultAsync بدل FindAsync لأن FindAsync بتتجاهل فلتر الـ Soft Delete
    public async Task<T?> GetByIdAsync(int id)
        => await _set.FirstOrDefaultAsync(e => e.Id == id);

    public async Task<IReadOnlyList<T>> GetAllAsync()
        => await _set.ToListAsync(); // كل السجلات غير المحذوفة

    public async Task<T?> FirstOrDefaultAsync(
        Expression<Func<T, bool>> predicate,
        params Expression<Func<T, object>>[] includes)
        => await BuildQuery(includes).FirstOrDefaultAsync(predicate); // أول سجل بيحقق الشرط

    public async Task<IReadOnlyList<T>> FindAsync(
        Expression<Func<T, bool>> predicate,
        params Expression<Func<T, object>>[] includes)
        => await BuildQuery(includes).Where(predicate).ToListAsync(); // كل السجلات اللي بتحقق الشرط

    public async Task<bool> AnyAsync(Expression<Func<T, bool>> predicate)
        => await _set.AnyAsync(predicate); // في سجل بيحقق الشرط؟

    public async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null)
        => predicate is null
            ? await _set.CountAsync()            // من غير شرط: عدد الكل
            : await _set.CountAsync(predicate);  // بشرط: عدد اللي بيحققه

    public IQueryable<T> Query() => _set; // بنرجع الجدول كـ IQueryable للاستعلامات المركبة (التنفيذ بيحصل لما نطلب ToListAsync)

    public async Task AddAsync(T entity)
        => await _set.AddAsync(entity); // بنضيف السجل للـ Context (لسه مش اتحفظ في الداتابيز)

    public void Update(T entity)
        => _context.Entry(entity).State = EntityState.Modified; // بنعلّم السجل ده بس إنه اتعدّل، من غير ما نلمس العلاقات المرتبطة بيه

    public void Remove(T entity)
    {
        entity.IsDeleted = true;                          // Soft Delete: بنعلّم السجل إنه محذوف
        _context.Entry(entity).State = EntityState.Modified; // ونعلّمه إنه اتعدّل عشان يتحفظ التغيير
    }
}