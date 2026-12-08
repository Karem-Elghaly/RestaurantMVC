using System.Linq.Expressions;          // عشان Expression<Func<...>> (شروط البحث)
using Restaurant.Domain.Common;         // عشان BaseEntity

namespace Restaurant.Application.Interfaces.Repositories; // مساحة اسم عقود الـ Repositories

// Interface عام لأي جدول: T لازم يرث من BaseEntity (where T : BaseEntity)
public interface IGenericRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id); // جيب سجل بالـ Id، وبيرجع null لو مش موجود

    Task<IReadOnlyList<T>> GetAllAsync(); // جيب كل السجلات

    // جيب أول سجل يحقق الشرط، ومعاه Includes اختيارية لتحميل العلاقات (زي Category)
    Task<T?> FirstOrDefaultAsync(
        Expression<Func<T, bool>> predicate,           // الشرط، مثال: x => x.Name == "Pizza"
        params Expression<Func<T, object>>[] includes); // العلاقات اللي عايز تحملها مع السجل

    // جيب كل السجلات اللي تحقق الشرط ومعاها Includes اختيارية
    Task<IReadOnlyList<T>> FindAsync(
        Expression<Func<T, bool>> predicate,           // الشرط
        params Expression<Func<T, object>>[] includes); // العلاقات

    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate); // في سجل واحد على الأقل بيحقق الشرط؟

    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null); // عدد السجلات (كلها أو بشرط)

    // بيرجع IQueryable لما نحتاج استعلام مركب (فلترة + ترتيب + Pagination) وننفذه بعدين
    IQueryable<T> Query();

    Task AddAsync(T entity); // أضف سجل جديد (لسه مش اتحفظ، الحفظ في UnitOfWork)

    void Update(T entity); // علّم السجل إنه اتعدّل

    void Remove(T entity); // احذف السجل (هننفذها Soft Delete: IsDeleted = true)
}