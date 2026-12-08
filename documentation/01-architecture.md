# معماری پروژه

چهار پروژهٔ این Solution بر اساس جهت وابستگی جدا شده‌اند. اگر قرار باشد SQLite عوض شود، قرارداد لایهٔ Application و Controllerها مستقیم به SQLite وابسته نیستند.

```mermaid
flowchart TD
  Web["WebApi"] --> App["Application"]
  Web --> Infra["Infrastructure"]
  Infra --> App
  App --> Domain["Domain"]
```

| لایه | نمونهٔ واقعی | کار |
| --- | --- | --- |
| Domain | `Entities/Ticket.cs`، `Enums/TicketStatus.cs` | ساختار داده و گزینه‌های دامنه |
| Application | `Services/TicketService.cs`، `Interfaces/Repositories.cs`، `DTOs` | کاربردهای تیکت، سیاست دسترسی، اعتبارسنجی وابسته به داده و قرارداد دسترسی به داده |
| Infrastructure | `Data/HelpDeskDbContext.cs`، `Repositories/TicketRepository.cs`، `Security/UserPasswords.cs` | استفاده از EF Core، SQLite و PasswordHasher |
| WebApi | `Controllers`، `Views`، `wwwroot`، `Middleware` | مسیر HTTP، Razor، هویت، تنظیم پاسخ و فایل استاتیک |

در `Application/DependencyInjection.cs` سرویس‌ها با `AddScoped` ثبت شده‌اند. در `Infrastructure/DependencyInjection.cs` همان روش پیاده‌سازی Repository و DbContext را ثبت می‌کند. در یک درخواست، `TicketRepository` و `UserRepository` یک DbContext مشترک دارند. درخواست دیگر Scope مستقل دارد. `TicketService` وابستگی‌ها را از Primary Constructor می‌گیرد و خودش آن‌ها را نمی‌سازد.

استاد در نمونهٔ سفارش، Unit of Work و تراکنش صریح برای هماهنگی چند تغییر داشت. این پروژه هر Use Case را با یک `SaveChangesAsync` ذخیره می‌کند. به همین دلیل، مسئولیت ذخیره‌سازی در Repository است و کلاس Unit of Work جدا ندارد. در مقایسه با BootCamp.Manager، PageQuery و فیلترها پیش از خواندن صفحه در دیتابیس به کوئری اضافه می‌شوند.
