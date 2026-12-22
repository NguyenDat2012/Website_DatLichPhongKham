using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using Website_DatLichPhongKham.Data;
using Website_DatLichPhongKham.Models;

namespace Website_DatLichPhongKham.Controllers
{
    public class HomeController : Controller
    {
        private const int count = 3;
       
        private readonly QlDatLichPhongKhamContext _context;

        public HomeController(
            QlDatLichPhongKhamContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            if (User.IsInRole("1"))
            {
                return RedirectToAction("Index", "QuanTri");
            } else if (User.IsInRole("2"))
            {
                return RedirectToAction("Index", "BacSi");
            }

            List<DichVu> services = await _context.DichVus
                .Where(d => d.TrangThai)
                .OrderBy(d => d.Id)
                .Take(count)
                .ToListAsync();


            List<BacSi> doctorRows = await _context.BacSis
                .Where(b => b.TrangThai && b.MaTaiKhoanNavigation.TrangThai)
                .OrderBy(b => b.Id)
                .Take(count)
                .Include(b => b.BacSiDichVus.Where(l => l.TrangThai && l.MaDichVuNavigation.TrangThai))
                    .ThenInclude(l => l.MaDichVuNavigation)
                .ToListAsync();

            ViewData["services"] = services;

            return View(doctorRows);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
