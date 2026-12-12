using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Entities;
using LibraryManagementSystem.Domain.Enums;

namespace LibraryManagementSystem.WinForms;

internal sealed class DanhMucSach(NghiepVuMuon app, PhienLamViec user)
{
    public object DanhMuc()
    {
        var titles = app.Sach.DanhSachDauSach(user);
        var copies = app.Sach.DanhSachCuon(user).ToLookup(x => x.MaKe);
        var shelves = app.Sach.DanhMuc<KeSach>(user);
        var authors = titles.SelectMany(x => x.DanhSachMaTacGia).ToLookup(x => x);
        var genres = titles.ToLookup(x => x.MaTheLoai);
        var publishers = titles.ToLookup(x => x.MaNXB);
        return new {
            TacGia = app.Sach.DanhMuc<TacGia>(user).Select(x => new {
                x.MaTacGia, x.HoTen, SoDauSach = authors[x.MaTacGia].Count() }),
            TheLoai = app.Sach.DanhMuc<TheLoai>(user).Select(x => new {
                x.MaTheLoai, x.TenTheLoai, SoDauSach = genres[x.MaTheLoai].Count() }),
            NhaXuatBan = app.Sach.DanhMuc<NhaXuatBan>(user).Select(x => new {
                x.MaNXB, x.TenNXB, SoDauSach = publishers[x.MaNXB].Count() }),
            KeSach = shelves.Select(x => new {
                x.MaKe, x.ViTri.Khu, x.ViTri.Tang, x.ViTri.Day, x.DangSuDung, SoCuon = copies[x.MaKe].Count() }),
            ViTriKe = shelves.GroupBy(x => x.ViTri).Select(g => new {
                g.Key.Khu, g.Key.Tang, g.Key.Day, SoCuon = g.Sum(x => copies[x.MaKe].Count()) })
        };
    }

    public object Sach(bool danhSachCuon, string keyword, bool available, string? source, Dictionary<string,string> filter)
    {
        var matches = app.TraCuuThongKe.TraCuu(user, keyword, filter.GetValueOrDefault("Mã thể loại"), available);
        var copies = app.Sach.DanhSachCuon(user);
        if (danhSachCuon)
        {
            var details = copies.ToDictionary(x => x.MaCuon);
            var shelves = source == "ViTriKe" ? app.Sach.DanhMuc<KeSach>(user)
                .Where(x => x.ViTri.Khu == filter["Khu"] && x.ViTri.Tang == filter["Tầng"] && x.ViTri.Day == filter["Dãy"])
                .Select(x => x.MaKe).ToHashSet() : null;
            return matches.Where(x => source != "DauSach" || x.MaDauSach == filter["Mã đầu sách"])
                .SelectMany(x => x.Cuon.Where(c => (source != "DangMuon" || c.TrangThai == TrangThaiCuonSach.DangMuon)
                    && (source != "KeSach" || c.MaKe == filter["Mã kệ"])
                    && (shelves == null || shelves.Contains(c.MaKe!)))
                .Select(c => new {
                    c.MaCuon, x.TenSach, x.MaDauSach, c.MaKe, c.ViTri, details[c.MaCuon].ViTriChiTiet,
                    TinhTrangVatLy = c.TinhTrang, TrangThaiLuuThong = c.TrangThai,
                    details[c.MaCuon].GiaBia, details[c.MaCuon].GiaDinhGia,
                    details[c.MaCuon].QuyenSoHuu, details[c.MaCuon].MaPheDuyetGia, details[c.MaCuon].PhienBanDuLieu
                })).ToArray();
        }
        var titles = app.Sach.DanhSachDauSach(user).ToDictionary(x => x.MaDauSach);
        var counts = copies.ToLookup(x => x.MaDauSach);
        var genres = new Dictionary<string,string>();
        var publishers = new Dictionary<string,string>();
        if (user.VaiTro != VaiTro.DocGia)
        {
            genres = app.Sach.DanhMuc<TheLoai>(user).ToDictionary(x => x.MaTheLoai,x => x.TenTheLoai);
            publishers = app.Sach.DanhMuc<NhaXuatBan>(user).ToDictionary(x => x.MaNXB,x => x.TenNXB);
        }
        return matches.Where(x => source switch {
            "TacGia" => titles[x.MaDauSach].DanhSachMaTacGia.Contains(filter["Mã tác giả"]),
            "NhaXuatBan" => titles[x.MaDauSach].MaNXB == filter["Mã NXB"], _ => true
        }).Select(x => {
            var d = titles[x.MaDauSach];
            return new {
                x.MaDauSach, x.TenSach, TacGia = string.Join(", ",x.TacGia),
                TheLoai = genres.GetValueOrDefault(d.MaTheLoai,d.MaTheLoai),
                NhaXuatBan = publishers.GetValueOrDefault(d.MaNXB ?? "",d.MaNXB ?? "—"),
                SoCuon = counts[x.MaDauSach].Count(), x.NgonNgu, x.PhienBan, d.GiaBia, d.MaTheLoai, d.MaNXB,
                MaTacGia = string.Join(", ",d.DanhSachMaTacGia)
            };
        }).ToArray();
    }
}
