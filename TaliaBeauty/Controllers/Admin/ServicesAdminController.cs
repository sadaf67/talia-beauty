using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaliaBeauty.Data;
using TaliaBeauty.Models;
using TaliaBeauty.Models.ViewModels;

namespace TaliaBeauty.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    [Route("Admin/Services/[action]")]
    public class ServicesAdminController : Controller
    {
        private readonly AppDbContext _db;
        public ServicesAdminController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index()
            => View("~/Views/Admin/Services/Index.cshtml", await _db.Services.OrderBy(s => s.SortOrder).ToListAsync());

        public IActionResult Create() => View("~/Views/Admin/Services/Create.cshtml", new ServiceFormViewModel());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ServiceFormViewModel model)
        {
            if (ModelState.IsValid)
            {
                _db.Services.Add(new Service
                {
                    TitleFa = model.TitleFa.Trim(),
                    TitleEn = model.TitleEn.Trim(),
                    DescriptionFa = model.DescriptionFa.Trim(),
                    DescriptionEn = model.DescriptionEn.Trim(),
                    IconClass = string.IsNullOrWhiteSpace(model.IconClass) ? "fa-sparkles" : model.IconClass.Trim(),
                    Price = model.Price,
                    SortOrder = model.SortOrder,
                    DurationMinutes = model.DurationMinutes,
                    IsActive = model.IsActive,
                    CreatedAt = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();
                return Redirect("/Admin/Services/Index");
            }
            return View("~/Views/Admin/Services/Create.cshtml", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var item = await _db.Services.FindAsync(id);
            if (item == null) return NotFound();
            return View("~/Views/Admin/Services/Edit.cshtml", new ServiceFormViewModel
            {
                Id = item.Id,
                TitleFa = item.TitleFa,
                TitleEn = item.TitleEn,
                DescriptionFa = item.DescriptionFa,
                DescriptionEn = item.DescriptionEn,
                IconClass = item.IconClass,
                Price = item.Price,
                SortOrder = item.SortOrder,
                DurationMinutes = item.DurationMinutes,
                IsActive = item.IsActive
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ServiceFormViewModel model)
        {
            if (ModelState.IsValid)
            {
                var item = await _db.Services.FindAsync(model.Id);
                if (item == null) return NotFound();

                item.TitleFa = model.TitleFa.Trim();
                item.TitleEn = model.TitleEn.Trim();
                item.DescriptionFa = model.DescriptionFa.Trim();
                item.DescriptionEn = model.DescriptionEn.Trim();
                item.IconClass = string.IsNullOrWhiteSpace(model.IconClass) ? "fa-sparkles" : model.IconClass.Trim();
                item.Price = model.Price;
                item.SortOrder = model.SortOrder;
                item.DurationMinutes = model.DurationMinutes;
                item.IsActive = model.IsActive;
                await _db.SaveChangesAsync();
                return Redirect("/Admin/Services/Index");
            }
            return View("~/Views/Admin/Services/Edit.cshtml", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _db.Services.FindAsync(id);
            if (item != null)
            {
                if (await _db.Appointments.AnyAsync(a => a.ServiceId == id))
                    item.IsActive = false;
                else
                    _db.Services.Remove(item);
                await _db.SaveChangesAsync();
            }
            return Redirect("/Admin/Services/Index");
        }
    }
}
