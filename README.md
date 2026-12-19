# FoxyModa — نسخهٔ ۷.۰ (پروفایل‌های فروشگاه)

[ارتقا از ۶.۷، قرارداد و آزمون پروفایل‌ها](docs/Profiles-7.0.fa.md) · برای این ارتقا Migration جدید لازم نیست.

[راهنمای مدیریت نشست‌ها، API و آزمون نسخهٔ ۶.۷](docs/Sessions-6.7.fa.md)

برای ارتقا از ۶.۶ تغییر دیتابیس و Migration جدید لازم نیست. پس از پشتیبان‌گیری، فایل `.env` خود را حفظ کنید و API و فروشگاه را با هم به‌روز کنید.

[راهنمای آزمایش ورود، تنظیمات و گزارش بررسی نسخهٔ ۶.۶](docs/MobileAccess-6.6.fa.md)

برای ارتقا از ۶.۵.۲، ابتدا از دیتابیس و فایل محلی `.env` پشتیبان بگیرید. رمز فعلی PostgreSQL را حفظ کنید. برای آزمایش با پیامک شبیه‌سازی‌شده فقط از دیتابیس توسعه با داده‌های ساختگی استفاده کنید.

[تصمیم‌های تأییدشده ۱۹ تا ۲۵، مدل مجوزها، محدودیت‌ها و ارتقا](docs/Authorization-6.5.2.fa.md)

[آزمون آمادگی API و رفع خطای ۵۰۳](docs/Readiness.fa.md)

[مدل هویت، ERD و وضعیت Migration](docs/Identity-6.4.fa.md)

[تصمیمات معماری و طراحی هویت](docs/Identity-6.3.fa.md)

در ۶.۵.۲، ۴۹ بررسی دامنه و کاربرد و ۳۴ بررسی PostgreSQL 17.9 موفق بود. ارزیابی دسترسی از دیتابیس و کنترل دعوت با سیاست آزمایشی بررسی شد. ارائه‌دهنده سیاست عملیاتی تفویض و اتصال به API هنوز فعال نیستند. ارتقا نقش‌های قبلی را حفظ می‌کند، بدون مجوز پیش‌فرض. از دیتابیس موجود پشتیبان بگیرید.

برای تکرار آزمون از `backend` پس از راه‌اندازی PostgreSQL توسعه و تنظیم متغیر اتصال طبق راهنمای پایین، پیش از اجرای API:

```powershell
$env:FOXYMODA_TEST_POSTGRES = $env:ConnectionStrings__FoxyModa
dotnet run --project tests/PostgresChecks
```

فقط از سرور آزمایشی با مجوز ساخت دیتابیس استفاده کنید. برنامه به پایگاه `postgres` وصل می‌شود و یک دیتابیس با نام تصادفی `foxymoda_test_...` می‌سازد و در پایان حذف می‌کند. در صورت قطع ناگهانی، نام آن در خروجی ابتدای اجرا ثبت شده است. این آزمون جایگزین نصب Migration روی دیتابیس توسعه نیست.

از پوشه backend برای بررسی مستقل قواعد دامنه `dotnet run --project tests/DomainChecks` را اجرا کنید. این بررسی به PostgreSQL نیاز ندارد.

- شناسه داخلی long و شناسه عمومی UUIDv7 است. در API فقط شناسه عمومی ارسال شود؛ مجوز دسترسی باید جداگانه کنترل شود.
- حساب ورود با پروفایل صاحب اندازه متفاوت است. هر حساب حداکثر یک پروفایل خود و چند پروفایل دیگر دارد. اندازه‌ها در مرحله Customization به پروفایل متصل می‌شوند.
- نقش سازمانی به عضویت تعلق دارد، نه به کل حساب. برای تغییر عضویت و نقش ابتدا مجموعه مربوط را بارگذاری کنید. پیش از فراخوانی Join یا Grant اعتبار سازمان، نقش و اختیار درخواست‌کننده باید در لایه کاربرد بررسی شود. هنوز API مدیریت عضویت نداریم.
- Money جمع و تفریق هم‌ارز و نمایش ریال به تومان را پشتیبانی می‌کند. اعتبار کد ارز، انتخاب ارز پایه قابل تنظیم، نرخ تبدیل و گرد کردن در لایه مالی تکمیل می‌شوند. ارز پایه اولیه IRR است.

اسکلت توسعه، نه نسخهٔ آمادهٔ انتشار. پیش‌نیاز ویندوز: VS Code، Git، .NET 10 SDK، Node.js 24 LTS و Docker Desktop با WSL2. دستورات را در PowerShell از ریشه اجرا کنید.

```powershell
if (!(Test-Path .env)) { "POSTGRES_PASSWORD=$([guid]::NewGuid().ToString('N'))" | Set-Content -Encoding ascii .env }
$password = (Get-Content .env -Raw).Trim().Split('=')[1]
$env:ConnectionStrings__FoxyModa = "Host=localhost;Database=foxymoda;Username=foxymoda;Password=$password"
docker compose up -d
cd backend
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Otp__LocalInbox = 'true'
dotnet tool restore
dotnet build
# پس از آماده شدن PostgreSQL
dotnet ef database update --project src/Modules/Identity/Infrastructure --startup-project src/Api --context IdentityDbContext
dotnet run --project src/Api --no-launch-profile --urls http://127.0.0.1:5100
```

نشانی `http://localhost:5100/api/v1/health` فقط روشن بودن API را بررسی می‌کند. فایل محلی `.env` را نگه دارید و به Git اضافه نکنید. Compose فقط برای توسعه است. مسیر `http://localhost:5100/api/v1/health/ready` اتصال و تاریخچهٔ Migration هویت را بررسی می‌کند. Redis هنوز به برنامه وصل نشده است.

در ترمینال دوم از ریشه:

```powershell
cd frontend
npm ci
npm run typecheck
npm run dev -w storefront
```

برای اجرای هم‌زمان دو پنل در ترمینال‌های جدا از `frontend` دستورات `npm run dev -w partners` و `npm run dev -w admin` را اجرا کنید. پورت‌ها به ترتیب فروشگاه، همکاران و مدیریت 3000، 3001 و 3002 هستند. فایل package-lock.json در پروژه قرار دارد. بررسی TypeScript سه برنامه و Build فروشگاه با Webpack موفق بود. نصب تمیز npm ci و Build دو پنل تأیید نشده‌اند.

## قرارداد توسعه

- یک میزبان ASP.NET Core MVC Web API. در ماژول هویت، Application به Domain و Infrastructure به Application وابسته است. میزبان مسئول اتصال وابستگی‌هاست. منطق کسب‌وکار وارد کنترلر نمی‌شود.
- کل ۳۲ حوزه در دامنه پروژه باقی می‌مانند. ماژول‌ها به تدریج ساخته می‌شوند. مدل اولیه Identity و کلاس‌های مشترک به اسکلت اضافه شده‌اند.
- PostgreSQL مشترک، هر ماژول مالک Schema، DbContext و تاریخچه Migration خود است. فقط EF Core Code First. Migrationهای InitialIdentity، OrganizationPermissions، MobileChallenges و StoreSessions موجودند؛ دوباره migrations add نزنید. برای ساخت یا ارتقای دیتابیس توسعه، با رشته اتصال تعریف‌شده در بخش بالا از backend:

```powershell
dotnet ef migrations has-pending-model-changes --project src/Modules/Identity/Infrastructure --startup-project src/Api --context IdentityDbContext
dotnet ef database update --project src/Modules/Identity/Infrastructure --startup-project src/Api --context IdentityDbContext
```
