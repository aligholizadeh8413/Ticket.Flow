# مرجع API

مبنای آدرس `http://localhost:8000` است. نمونه‌های قابل اجرا در `BootCamp.HelpDesk.http` هستند.

| مسیر | روش | سطح دسترسی |
| --- | --- | --- |
| `/api/auth/csrf` | GET | همه |
| `/api/auth/login` | POST | همه، با توکن ضدجعل |
| `/api/auth/me` | GET | حساب واردشده |
| `/api/auth/logout` | POST | حساب واردشده |
| `/api/tickets` | GET | فهرست متناسب با نقش |
| `/api/tickets` | POST | مدیر و کارمند |
| `/api/tickets/{id}` | GET، PUT | فقط در محدودهٔ همان نقش و فیلدهای مجاز |
| `/api/tickets/{id}` | DELETE | مدیر |
| `/api/tickets/{id}/assign` | PUT | مدیر |
| `/api/tickets/{id}/status` | PUT | مدیر یا کارشناس مسئول |
| `/api/tickets/stats` | GET | آمار تیکت‌های مجاز |
| `/api/users` | GET، POST | مدیر |
| `/api/users/{id}` | GET، PUT | مدیر |
| `/api/users/technicians` | GET | مدیر، فقط کارشناسان فعال |
| `/api/users/me` | PUT | حساب واردشده |
| `/api/users/me/password` | PUT | حساب واردشده، همراه رمز فعلی |

برای ثبت، بدنهٔ نمونه `{"title":"خرابی چاپگر","description":"کاغذ گیر می‌کند.","category":"Hardware","priority":"Normal"}` است. مدیر می‌تواند requesterId بفرستد. شناسهٔ کارمند از Claim می‌آید. در ویرایش فقط فیلدهای ارسالی و مجاز تغییر می‌کنند و `version` الزامی است. Admin به همراه Version می‌تواند AssigneeId را عدد یا null بفرستد. برای DELETE همان نسخه در Query String قرار می‌گیرد.

فیلترهای `search`، `status`، `priority`، `category`، `assigneeId` اعمال می‌شوند. `requesterId` و `site` ویژهٔ مدیرند. اندازهٔ صفحه ۱ تا ۱۰۰ و پیش‌فرض ۱۰ است. ترتیب از جدید به قدیم و برای زمان برابر بر اساس Id است. `totalCount` قبل از Skip/Take از همان مجموعهٔ مجاز شمرده می‌شود.

| وضعیت | نمونه |
| --- | --- |
| 200، 201، 204 | خواندن یا ویرایش، ایجاد همراه Location، عملیات بدون بدنه |
| 400 | عنوان خالی، Enum نامعتبر، توکن ضدجعل نامعتبر، ارجاع به کارمند |
| 401، 403، 404 | نشست نامعتبر، عملیات ممنوع، یا تیکت ناموجود / خارج از محدوده |
| 409 | مثلاً نسخهٔ قدیمی، نام کاربری تکراری یا شروع کار بدون ارجاع |
| 429 | عبور از محدودیت Login |
| 500 | خطای غیرمنتظره، با پیام فارسی کلی و شناسهٔ پیگیری |
