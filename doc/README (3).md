# FoxyModa — مرحله ۶.۵

[مدل هویت، ERD و وضعیت Migration](docs/Identity-6.4.fa.md)

[تصمیمات معماری و طراحی هویت](docs/Identity-6.3.fa.md)

کنترل دسترسی سازمانی فعلاً تابعی مستقل در Application است، نه محافظ API. نتیجهٔ اجرای ۶.۵ روی PostgreSQL 17.9: یازده بررسی موفق، شامل اجرای مجدد Migration، یکتایی موبایل، تعارض نسخه با دو DbContext و بازگشت تراکنش پذیرش دعوت پس از لغو. این‌ها آزمون بار یا بررسی مجوزهای دعوت نیستند.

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
dotnet tool restore
dotnet build
dotnet run --project src/Api --no-launch-profile --urls http://localhost:5100
```

نشانی `http://localhost:5100/api/v1/health` فقط روشن بودن API را بررسی می‌کند. فایل محلی `.env` را نگه دارید و به Git اضافه نکنید. Compose فقط برای توسعه است. Redis هنوز به برنامه وصل نشده است.

در ترمینال دوم از ریشه:

```powershell
cd frontend
npm install
npm run typecheck
npm run dev -w storefront
```

برای اجرای هم‌زمان دو پنل در ترمینال‌های جدا از `frontend` دستورات `npm run dev -w partners` و `npm run dev -w admin` را اجرا کنید. پورت‌ها به ترتیب فروشگاه، همکاران و مدیریت 3000، 3001 و 3002 هستند. پس از اولین نصب موفق فایل package-lock.json را در Git نگه دارید.

## قرارداد توسعه

- یک میزبان ASP.NET Core MVC Web API. در ماژول هویت، Application به Domain و Infrastructure به Application وابسته است. میزبان مسئول اتصال وابستگی‌هاست. منطق کسب‌وکار وارد کنترلر نمی‌شود.
- کل ۳۲ حوزه در دامنه پروژه باقی می‌مانند. ماژول‌ها به تدریج ساخته می‌شوند. مدل اولیه Identity و کلاس‌های مشترک به اسکلت اضافه شده‌اند.
- PostgreSQL مشترک، هر ماژول مالک Schema، DbContext و تاریخچه Migration خود است. فقط EF Core Code First. اولین Migration به نام InitialIdentity قبلاً تولید شده است؛ دوباره migrations add نزنید. برای آزمایش روی PostgreSQL خالی توسعه، با رشته اتصال تعریف‌شده در بخش بالا از backend:

```powershell
dotnet ef migrations has-pending-model-changes --project src/Modules/Identity/Infrastructure --startup-project src/Api --context IdentityDbContext
dotnet ef database update --project src/Modules/Identity/Infrastructure --startup-project src/Api --context IdentityDbContext
```
