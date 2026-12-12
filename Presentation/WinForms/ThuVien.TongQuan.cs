using LibraryManagementSystem.Domain.Enums;

namespace LibraryManagementSystem.WinForms;

internal sealed partial class ThuVien
{
    private ChiSo? Metric => source == "TongQuan" && Enum.TryParse<ChiSo>(filter.GetValueOrDefault("ChiSo"),out var id) ? id : null;

    private void OpenMetric(ChiSo id)
    {
        bool reader = session.VaiTro == VaiTro.DocGia;
        var (target,label) = id switch {
            ChiSo.DauSach => ("Đầu sách",""),
            ChiSo.CuonSach or ChiSo.SanSang => ("Cuốn sách",""),
            ChiSo.DocGia => ("Danh sách độc giả",""),
            ChiSo.DangMuon when reader => ("Lượt đang mượn","Sách tôi đang mượn"),
            ChiSo.DangMuon => ("Cuốn sách","Cuốn đang mượn"),
            ChiSo.The when reader => ("Lịch sử và nghĩa vụ","Thẻ thư viện của tôi"),
            ChiSo.The => ("Danh sách thẻ","Thẻ còn hiệu lực"),
            ChiSo.QuaHan when reader => ("Lượt đang mượn","Sách tôi quá hạn"),
            ChiSo.QuaHan => ("Thống kê theo kỳ","Các lượt mượn quá hạn"),
            ChiSo.CongNo when reader => ("Lịch sử và nghĩa vụ","Khoản tôi còn nợ"),
            ChiSo.CongNo => ("Thống kê theo kỳ","Các khoản phải thu"),
            ChiSo.DangCho => ("Danh sách đăng ký",reader ? "Đăng ký của tôi đang chờ" : "Đăng ký đang chờ"),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        if (!nodes.TryGetValue(target,out var node)) return;
        pendingKind = label.Length > 0 ? "TongQuan" : id == ChiSo.SanSang ? "SanSang" : null;
        pendingRow = new() { ["ChiSo"] = id.ToString(), ["Nhãn"] = label };
        try
        {
            nav.SelectedNode = node;
            node.EnsureVisible();
        }
        finally { pendingKind = null; pendingRow = null; }
    }

    private object MetricRows(ChiSo id)
    {
        var today = clock.HomNay;
        if (id == ChiSo.DangCho)
            return nghiepVu.HangCho.DanhSach(session).Where(x => x.TrangThai == TrangThaiDangKyCho.DangCho).ToArray();
        if (session.VaiTro == VaiTro.DocGia)
        {
            var mine = nghiepVu.TraCuuThongKe.XemNghiaVu(session);
            return id switch {
                ChiSo.The => mine.The,
                ChiSo.CongNo => mine.KhoanThu.Where(x => x.SoTienConNo() > 0)
                    .Select(x => new { x.MaKhoan, x.MaDongMuon, x.Loai, SoTienConNo = x.SoTienConNo(), x.TrangThai }).ToArray(),
                ChiSo.DangMuon => Dashboard.MyLoans(mine),
                ChiSo.QuaHan => Dashboard.MyLoans(mine).Where(x => x.HanTra < today).ToArray(),
                _ => throw new ArgumentOutOfRangeException(nameof(id))
            };
        }
        if (id == ChiSo.The) return nghiepVu.The.DanhSach(session).Where(x => x.ConHieuLuc(today)).ToArray();
        if (id == ChiSo.DangMuon)
            return catalog.Sach(true,keyword.Text.Trim(),false,"DangMuon",filter);
        var report = nghiepVu.TraCuuThongKe.ThongKe(session,DateOnly.MinValue,today);
        if (id == ChiSo.QuaHan) return report.QuaHan;
        return report.ChuaThu.Select(x => new {
            x.MaKhoan, x.MaDocGia, x.MaDongMuon, x.Loai, SoTienConNo = x.SoTienConNo(), x.TrangThai
        }).ToArray();
    }
}
