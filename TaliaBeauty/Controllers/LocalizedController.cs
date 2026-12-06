using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace TaliaBeauty.Controllers;

/// <summary>زبان صفحه از ?lang= یا کوکی talia-lang (پیش‌فرض فارسی).</summary>
public abstract class LocalizedController : Controller
{
    protected string Lang => ViewBag.Lang as string ?? "fa";
    protected bool IsEn => Lang == "en";

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var requested = context.HttpContext.Request.Query["lang"].ToString();
        var stored = context.HttpContext.Request.Cookies["talia-lang"];
        var lang = requested is "fa" or "en" ? requested : stored is "fa" or "en" ? stored : "fa";

        if (requested is "fa" or "en")
        {
            context.HttpContext.Response.Cookies.Append("talia-lang", lang, new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = context.HttpContext.Request.IsHttps,
                MaxAge = TimeSpan.FromDays(365)
            });
        }

        ViewBag.Lang = lang;
        base.OnActionExecuting(context);
    }
}
