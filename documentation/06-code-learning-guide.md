# راهنمای خواندن سورس

۱. `Domain/Entities/Ticket.cs` را بخوان. از روی آن توضیح بده چرا یک درخواست‌دهنده الزامی است ولی کارشناس می‌تواند بعداً تعیین شود.
۲. `Application/DTOs/Requests.cs` و `Responses.cs` را کنار آن باز کن. Request به شکل ورودی و محدودیت‌های HTTP نگاه می‌کند، و Response قرارداد قابل نمایش است. `UserResponse` هرگز PasswordHash ندارد. `TicketResponse.From` نمونهٔ نگاشت دستی است.
۳. `TicketsController` را دنبال کن تا ببینی مسیر HTTP، فراخوانی سرویس و انتخاب 201 جدا مانده‌اند. `TicketService` تعیین می‌کند چه کسی کدام فیلد را تغییر می‌دهد.
۴. `ITicketRepository` قرارداد است. `TicketRepository` آن را پیاده می‌کند. `PageAsync` با IQueryable شروع می‌شود و تا CountAsync یا ToListAsync کوئری اجرا نمی‌شود.
۵. در `DependencyInjection.cs` هر دو لایه، Lifetime را پیدا کن. `Program.cs` composition root است؛ شناسهٔ نشست و middlewareها و مسیرها همان‌جا وصل می‌شوند.
۶. `PagesController` HTML را از Razor برمی‌گرداند. `_Layout.cshtml` با `User.IsInRole` ناوبری را می‌چیند. از `_TicketDialog.cshtml` برای فرم و `tickets.js` برای تعامل استفاده شده است.
۷. با `BootCamp.HelpDesk.http` یک درخواست را عمداً بدون Version بفرست و پاسخ را ببین. فیلتر `status` یا `category` را عوض کن و تفاوت Items و TotalCount را توضیح بده.

`record` برای دادهٔ پاسخ و `class` برای موجودیت قابل‌تغییر EF و Request مناسب‌اند. `async Task<T>` در C# شبیه تابع `async def` است که نتیجهٔ T می‌دهد. `CancellationToken` از درخواست HTTP تا EF منتقل می‌شود. LINQ برای فیلتر کوئری، شبیه اضافه‌کردن عبارت WHERE پیش از اجرای SQL است.
