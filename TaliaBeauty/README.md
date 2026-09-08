# TaliaBeauty

وب‌سایت دو‌زبانه کلینیک زیبایی با ASP.NET Core MVC، Entity Framework Core، SQL Server و ASP.NET Core Identity.

## اجرای محلی

پیش‌نیازها: .NET 8 SDK و SQL Server. رشته اتصال در `appsettings.json` قرار دارد و در محیط واقعی باید با Secret یا Environment Variable جایگزین شود.

```powershell
dotnet restore
dotnet ef database update
dotnet user-secrets set "AdminSeed:Email" "your-admin@example.com"
dotnet user-secrets set "AdminSeed:Password" "A-Strong-Unique-Password"
dotnet run
```

اطلاعات تماس واقعی را در بخش `Clinic` تنظیم کنید. مقادیر خالی عمداً در سایت پنهان می‌شوند تا شماره یا آدرس جعلی نمایش داده نشود.

## ساختار

- `Controllers/HomeController.cs`: صفحات عمومی و ثبت امن درخواست نوبت
- `Controllers/Admin`: داشبورد، نوبت‌ها، خدمات، گالری و ورود
- `Models/ViewModels`: مدل‌های ورودی محدود برای جلوگیری از overposting
- `Data/AppDbContext.cs`: مدل دیتابیس و داده اولیه خدمات
- `Data/DbInitializer.cs`: محتوای اولیه idempotent
- `Views`: رابط عمومی دو‌زبانه و پنل مدیریت فارسی
- `wwwroot/css/talia.css`: سیستم طراحی responsive و RTL/LTR

## ملاحظات تولید

- تصویر `wwwroot/images/dr-talia-hero.png` با ابزار تولید تصویر ساخته شده و در UI با عنوان «تصویر نمایشی» مشخص است. پیش از انتشار واقعی آن را با تصویر دارای مجوز پزشک جایگزین کنید.
- نام، مدارک، آمار، شماره تماس، آدرس و شبکه‌های اجتماعی واقعی باید توسط مالک کسب‌وکار تأیید شوند.
- رمز ادمین در سورس نیست؛ فقط از User Secrets یا متغیر محیطی استفاده کنید.
- آپلود گالری فقط JPEG/PNG/WebP معتبر تا سقف ۵ مگابایت را می‌پذیرد.
- برای استقرار، HTTPS، نسخه پشتیبان دیتابیس، نگهداری امن Data Protection keys و مانیتورینگ را تنظیم کنید.
