# طراحی دیتابیس

```mermaid
erDiagram
  USER ||--o{ TICKET : requests
  USER |o--o{ TICKET : handles
  USER {
    int Id PK
    string Username UK
    string PasswordHash
    string FullName
    string Role
    string Site
    bool IsActive
    datetime CreatedAt
  }
  TICKET {
    int Id PK
    string Title
    string Description
    string Status
    string Priority
    string Category
    int RequesterId FK
    int AssigneeId FK
    datetime CreatedAt
    datetime UpdatedAt
    datetime ClosedAt
    guid Version
  }
```

`RequesterId` الزامی است. `AssigneeId` و `ClosedAt` می‌توانند null باشند. `RequestedTickets` و `AssignedTickets` دو Navigation Property جدا روی User هستند. در `HelpDeskDbContext.OnModelCreating` هر رابطه با Fluent API تنظیم شده و حذف User با تیکت وابسته محدود شده است. Site یک متن روی User است و فیلتر واحد سازمانی، Site فعلی درخواست‌دهنده را می‌سنجد.

`Username` قبل از ثبت به حروف کوچک تبدیل می‌شود و Unique Index با `NOCASE` دارد. Enumها در دیتابیس به شکل متن ذخیره می‌شوند. DateTime در سمت سرور با UTC ساخته می‌شود و Value Converter هنگام خواندن UTC بودن را مشخص می‌کند. برای کاربر `Intl.DateTimeFormat` تاریخ شمسی و زمان محلی نشان می‌دهد.

`CK_Tickets_Status` سازگاری ClosedAt و وضعیت و داشتن Assignee هنگام InProgress را بررسی می‌کند. دو Trigger در `InitialCreate` جلوی ناسازگاری ناشی از ارجاع و غیرفعال‌کردن هم‌زمان را می‌گیرند. پیام قابل‌فهم ابتدا در Service صادر می‌شود و محدودیت دیتابیس از ثبت ناسازگار در زمان مسابقهٔ دو درخواست جلوگیری می‌کند.

`Version` یک GUID و Concurrency Token است. Service نسخهٔ ارسالی را چک می‌کند و موقع ذخیره GUID جدید می‌سازد. EF مقدار اولیهٔ نسخه را هم در WHERE یک UPDATE یا DELETE می‌گذارد. تغییر میان خواندن و ذخیره به خطای concurrency در EF و سپس پاسخ 409 تبدیل می‌شود.

Migration از روی مدل EF Core تولید شده و همراه Designer و Snapshot در سورس است. با `dotnet ef database update` به جدول‌های واقعی SQLite تبدیل می‌شود. `DatabaseSeeder` همین کار را در اجرای معمول انجام می‌دهد و سپس در صورت نبود حساب admin، آن را با رمز تنظیم‌شده می‌سازد.
