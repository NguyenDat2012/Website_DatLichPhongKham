using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Website_DatLichPhongKham.Data;
using Website_DatLichPhongKham.Models;

namespace Website_DatLichPhongKham.Controllers;

public class DichVuController : Controller
{
    private readonly QlDatLichPhongKhamContext _context;

    public DichVuController(QlDatLichPhongKhamContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? loai)
    {
        loai = string.IsNullOrWhiteSpace(loai) ? null : loai.Trim();

        IQueryable<DichVu> dangHoatDong = _context.DichVus
            .AsNoTracking()
            .Where(d => d.TrangThai);

        // 1) Đếm dịch vụ theo từng Loai (dịch vụ chưa có Loai chỉ nằm trong "Tất cả")
        var nhom = await dangHoatDong
            .GroupBy(d => d.Loai)
            .Select(g => new { Loai = g.Key, SoLuong = g.Count(), MaDauTien = g.Min(d => d.Id) })
            .ToListAsync();

        List<LoaiDichVuItem> danhSachLoai = nhom
            .Where(x => !string.IsNullOrWhiteSpace(x.Loai))
            .OrderBy(x => x.MaDauTien)
            .Select(x => new LoaiDichVuItem { Ten = x.Loai!.Trim(), SoLuong = x.SoLuong })
            .ToList();

        // 2) Lấy danh sách dịch vụ (lọc theo Loai nếu có), chỉ lấy cột cần hiển thị
        IQueryable<DichVu> truyVan = dangHoatDong;
        if (loai != null)
        {
            truyVan = truyVan.Where(d => d.Loai == loai);
        }

        List<DichVuItem> dichVus = await truyVan
            .OrderBy(d => d.Id)
            .Select(d => new DichVuItem
            {
                Id = d.Id,
                TenDichVu = d.TenDichVu,
                MoTa = d.MoTa,
                GiaKham = d.GiaKham
            })
            .ToListAsync();

        DichVuPageViewModel model = new()
        {
            LoaiDangChon = loai,
            TongSoDichVu = nhom.Sum(x => x.SoLuong),
            DanhSachLoai = danhSachLoai,
            DichVus = dichVus
        };

        return View(model);
    }

    
}
