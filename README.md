# FoxyModa — مرحله ۶.۱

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
- کل ۳۲ حوزه در دامنه پروژه باقی می‌مانند. ماژول‌ها به تدریج ساخته می‌شوند. این نسخه فقط الگوی Identity و صفحات اولیه را دارد.
- PostgreSQL مشترک، هر ماژول مالک Schema، DbContext و تاریخچه Migration خود است. فقط EF Core Code First. مدل هویت هنوز تعیین نشده؛ فعلاً Migration نسازید. پس از تعریف مدل و در همان محیط دارای رشته اتصال، از backend:

```powershell
dotnet ef migrations add InitialIdentity --project src/Modules/Identity/Infrastructure --startup-project src/Api --context IdentityDbContext --output-dir Migrations
dotnet ef database update --project src/Modules/Identity/Infrastructure --startup-project src/Api --context IdentityDbContext
```
