# مسیر یک درخواست

```mermaid
sequenceDiagram
    participant UI as صفحه Razor و Fetch
    participant Web as Middleware و Controller
    participant App as TicketService
    participant Repo as Repository
    participant DB as SQLite
    UI->>Web: POST /api/tickets
    Web->>Web: Cookie، CSRF و اعتبارسنجی DTO
    Web->>App: CreateAsync با Actor
    App->>Repo: کاربر فعال را پیدا کن
    Repo->>DB: SELECT
    App->>Repo: Add و SaveAsync
    Repo->>DB: INSERT
    App-->>Web: TicketResponse
    Web-->>UI: 201 و Location
```

در `tickets.js` فرم با Fetch به API ارسال می‌شود. `TicketsController.Create` Actor را از Claims و داده را از DTO می‌گیرد. TicketService درخواست‌دهنده، عنوان، توضیحات، اولویت و دسته‌بندی را بررسی می‌کند. وضعیت Open و زمان UTC در همان‌جا تعیین می‌شوند. `TicketResponse.From` خروجی را بدون موجودیت EF یا hash می‌سازد.

برای ارجاع، UI شناسهٔ کارشناس و نسخهٔ تیکت را به `/assign` می‌فرستد. `AssignAsync` تیکت و Version را می‌سنجد، کارشناس فعال را پیدا می‌کند و یک Save انجام می‌دهد. مقدار Version جدید به UI برمی‌گردد تا درخواست بعدی تغییر وضعیت با همان نسخه ارسال شود.

`RequestLoggingMiddleware` از آغاز تا پایان درخواست زمان می‌گیرد، نام Route و HTTP status را به شکل ساختاریافته ثبت می‌کند. `ExceptionMiddleware` خطاهای Application را به ProblemDetails تبدیل می‌کند. `ActionLoggingFilter` فقط داخل MVC و پیش از اجرای Action نام Action را با سطح Debug ثبت می‌کند. حذف Filter مانع کار middleware نمی‌شود؛ دامنهٔ اثر آن‌ها متفاوت است. هیچ‌کدام بدنه یا کوکی درخواست را لاگ نمی‌کنند.
