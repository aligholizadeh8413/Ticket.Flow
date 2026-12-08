using BootCamp.HelpDesk.Application.Exceptions;
using BootCamp.HelpDesk.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BootCamp.HelpDesk.Infrastructure.Repositories;

internal static class SaveChanges
{
    public static async Task SaveCheckedAsync(this HelpDeskDbContext db, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AppException(ErrorKind.Conflict, "رکورد تغییر کرده است. آخرین نسخه را دریافت کنید.");
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            throw new AppException(ErrorKind.Conflict, "تغییر با داده‌های فعلی تداخل دارد. اطلاعات را تازه کنید.");
        }
    }
}
