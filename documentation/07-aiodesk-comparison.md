# مقایسه با AioDesk

در AioDesk مسیرهای FastAPI در `app/tickets/routes.py` و `portal_routes.py` قرار دارند. `service.py` ایجاد و ویرایش را مدیریت و `repository.py` SQL پارامتری SQLite اجرا می‌کند. در HelpDesk نقش‌ها در Cookie و Claims تعریف می‌شوند، EF Core دسترسی به SQLite را انجام می‌دهد و DataAnnotations و DTO مرز ورودی هستند. بخش Ticket Portal دیگر به توکن دستگاه متکی نیست؛ کارمند با حساب خودش وارد می‌شود. معادل Jinja2 در این پروژه Razor است و معادل مدل درخواست Pydantic، کلاس DTO و DataAnnotations است.

| فایل AioDesk | استفاده در HelpDesk |
| --- | --- |
| `templates/base.html` | `Views/Shared/_Layout.cshtml` با Sidebar، Header، SVG و ناوبری متناسب با نقش |
| `templates/tickets/tickets.html` | `Views/Pages/Tickets.cshtml` و partialهای جدول، فیلتر و فرم |
| `templates/tickets/portal.html` | `Views/Pages/MyTickets.cshtml` با ساختار کارت و فرم Portal |
| `templates/auth/login.html` | `Views/Auth/Login.cshtml` با بنر، نشان و فرم اصلی |
| `templates/components/logout-modal.html` | محتوای پنجرهٔ تأیید خروج در Layout با دیالوگ موجود تیکت‌ها |
| `static/css/{style,navigation,tickets,portal,auth}.css` | همان سبک‌ها در `wwwroot/css` با مسیر اصلاح‌شدهٔ فونت و چند تنظیم در `helpdesk.css` |
| `static/js/theme.js` و `script.js` | تم روشن/تاریک و رفتار باز و بسته شدن Navigation، با حذف رویدادهای ناوبری نامرتبط |
| `static/js/tickets.js`، `portal.js`، `logout-modal.js` | بازنویسی عملیات برای API، Cookie، CSRF و Query سمت سرور با حفظ ساختار نمایشی |
| `static/fonts/rokh/*.ttf` | نسخه‌های Medium، Bold و SemiBold |
| `static/icons/{logo,tab-icon,search}.png` و `static/images/login-fa.png` | نشان، Favicon، جست‌وجوی تزئینی و بنر اصلی ورود |

صفحات مدیریت حساب و تنظیمات از اجزای همان طرح استفاده می‌کنند. منوهای RMM، نصب Agent، کنترل‌های دستگاه، بازیابی رمز، ورود ثالث و قابلیت‌های زائد جدول اصلی حذف شده‌اند. جست‌وجوی تزئینی Header هیچ درخواست شبکه‌ای نمی‌دهد. جست‌وجوی داخل صفحه و فیلترها به `GET /api/tickets` وصل‌اند.
