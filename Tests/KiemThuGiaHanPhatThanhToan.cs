using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Infrastructure.Configuration;
using LibraryManagementSystem.Infrastructure.Gateways;

namespace LibraryManagementSystem.Tests;

// Bổ sung ca kiểm thử phân hệ mượn/trả (Quân): gia hạn, tính phạt theo lịch mở cửa,
// thu tiền sai, tìm lại sách sau tất toán mất và thanh lý.
// Ngày gốc 23/11/2026 (thứ Hai); hạn mượn sinh viên 14 ngày mở cửa = 09/12/2026 (thứ Tư).
internal static class KiemThuBoSungQuan
{
    private static readonly DateOnly HanGoc = new(2026, 12, 9);
    private static readonly DateOnly NgayNghi = new(2026, 12, 11);

    internal static int RunAll()
    {
        var cacCa = new (string Ten, Action Ca)[]
        {
            ("UC04 gia hạn 7 ngày mở cửa, bỏ qua Chủ nhật", GiaHanBayNgay),
            ("UC04 gia hạn 5 ngày bỏ qua ngày nghỉ đặc biệt", GiaHanNamNgayQuaNgayNghi),
            ("UC04 từ chối số ngày gia hạn khác 3/5/7, hạn không đổi", GiaHanSoNgaySai),
            ("UC04 từ chối gia hạn dòng đã quá hạn", GiaHanKhiQuaHan),
            ("UC05 tính phạt trễ không đếm Chủ nhật", PhatBoQuaChuNhat),
            ("UC05 tính phạt trễ không đếm ngày nghỉ đặc biệt", PhatBoQuaNgayNghi),
            ("UC06 từ chối thu thừa hoặc thu 0 đồng, không tạo phiếu thu", ThuSaiSoTien),
            ("UC06 từ chối phiếu thu lặp mã khoản", ThuLapMaKhoan),
            ("UC08 tìm lại sách sau khi đã tất toán mất thì không nhận trả", TimLaiSauTatToan),
            ("UC08 từ chối duyệt thanh lý cuốn còn dùng được", DuyetThanhLyCuonTot),
            ("UC08 cuốn đã thanh lý không thanh lý lại và không cho mượn", SauThanhLy)
        };

        int soLoi = 0;
        foreach (var (ten, ca) in cacCa)
        {
            try
            {
                ca();
                Console.WriteLine($"PASS: {ten}");
            }
            catch (Exception loi)
            {
                soLoi++;
                Console.WriteLine($"FAIL: {ten} — {loi.Message}");
            }
        }

        Console.WriteLine($"Bổ sung mượn/trả (Quân): {cacCa.Length - soLoi}/{cacCa.Length} PASS");
        return soLoi;
    }

    private static void GiaHanBayNgay()
    {
        using var f = new DuLieu();
        Bang(HanGoc, f.Doc<ChiTietMuon>("DM1").HanTra);
        // 10, 11, 12, (13 là Chủ nhật), 14, 15, 16, 17.
        Bang(new DateOnly(2026, 12, 17), f.App.GiaHan.GiaHan(f.DocGia(1), MaMoi(), "DM1", 7));
        Bang(true, f.Doc<ChiTietMuon>("DM1").DaGiaHan);
    }

    private static void GiaHanNamNgayQuaNgayNghi()
    {
        using var f = new DuLieu([NgayNghi]);
        Bang(HanGoc, f.Doc<ChiTietMuon>("DM1").HanTra);
        // 10, (11 nghỉ), 12, (13 Chủ nhật), 14, 15, 16.
        Bang(new DateOnly(2026, 12, 16), f.App.GiaHan.GiaHan(f.DocGia(1), MaMoi(), "DM1", 5));
    }

    private static void GiaHanSoNgaySai()
    {
        using var f = new DuLieu();
        TuChoi("SO_NGAY", () => f.App.GiaHan.GiaHan(f.DocGia(1), MaMoi(), "DM1", 4));
        TuChoi("SO_NGAY", () => f.App.GiaHan.GiaHan(f.DocGia(1), MaMoi(), "DM1", 10));
        Bang(HanGoc, f.Doc<ChiTietMuon>("DM1").HanTra);
        Bang(false, f.Doc<ChiTietMuon>("DM1").DaGiaHan);
    }

    private static void GiaHanKhiQuaHan()
    {
        using var f = new DuLieu();
        f.DatNgay(HanGoc.AddDays(1));
        TuChoi("GIA_HAN", () => f.App.GiaHan.GiaHan(f.DocGia(1), MaMoi(), "DM1", 3));
        Bang(HanGoc, f.Doc<ChiTietMuon>("DM1").HanTra);
    }

    private static void PhatBoQuaChuNhat()
    {
        using var f = new DuLieu();
        var ngayNhan = new DateOnly(2026, 12, 14);
        f.DatNgay(ngayNhan);
        // Trễ 10, 11, 12, 14 = 4 ngày mở cửa x 5.000.
        var kq = f.App.MuonTra.TraTungCuon(f.ThuThu, MaMoi(), "DM1", "C1",
            f.Chon("C1").PhienBan, ngayNhan, TinhTrangSach.Tot);
        Bang(20000m, kq.TienPhat);
        Bang(20000m, f.Doc<KhoanThu>(kq.MaKhoanPhat!).SoTienConNo());
    }

    private static void PhatBoQuaNgayNghi()
    {
        using var f = new DuLieu([NgayNghi]);
        var ngayNhan = new DateOnly(2026, 12, 14);
        f.DatNgay(ngayNhan);
        // Trễ 10, 12, 14 = 3 ngày mở cửa (11 nghỉ, 13 Chủ nhật).
        var kq = f.App.MuonTra.TraTungCuon(f.ThuThu, MaMoi(), "DM1", "C1",
            f.Chon("C1").PhienBan, ngayNhan, TinhTrangSach.Tot);
        Bang(15000m, kq.TienPhat);
    }

    private static void ThuSaiSoTien()
    {
        using var f = new DuLieu();
        string maKhoan = f.TraTre(2);
        TuChoi("TIEN", () => f.App.ThanhToan.XacNhanThu(f.ThuThu, MaMoi(),
            [new TienThu(maKhoan, 15000m)], "Biên nhận"));
        TuChoi("TIEN", () => f.App.ThanhToan.XacNhanThu(f.ThuThu, MaMoi(),
            [new TienThu(maKhoan, 0m)], "Biên nhận"));
        Bang(0, f.DocGiaoDich(tx => tx.Kho<PhieuThu>().LayTatCa().Count));
        Bang(TrangThaiKhoanThu.ChuaThu, f.Doc<KhoanThu>(maKhoan).TrangThai);
        Bang(10000m, f.Doc<KhoanThu>(maKhoan).SoTienConNo());
    }

    private static void ThuLapMaKhoan()
    {
        using var f = new DuLieu();
        string maKhoan = f.TraTre(2);
        TuChoi("KHOAN_THU", () => f.App.ThanhToan.XacNhanThu(f.ThuThu, MaMoi(),
            [new TienThu(maKhoan, 5000m), new TienThu(maKhoan, 5000m)], "Biên nhận"));
        TuChoi("KHOAN_THU", () => f.App.ThanhToan.XacNhanThu(f.ThuThu, MaMoi(), [], "Biên nhận"));
        Bang(0, f.DocGiaoDich(tx => tx.Kho<PhieuThu>().LayTatCa().Count));
        Bang(10000m, f.Doc<KhoanThu>(maKhoan).SoTienConNo());
    }

    private static void TimLaiSauTatToan()
    {
        using var f = new DuLieu();
        string maSuCo = f.App.SuCo.BaoMat(f.ThuThu, MaMoi(), "DM1", "Độc giả báo mất");
        string maKhoan = f.App.SuCo.ChotBoiThuong(f.ThuThu, MaMoi(), maSuCo, "Theo giá bìa")!;
        Bang(100000m, f.Doc<KhoanThu>(maKhoan).SoTienConNo());
        f.App.ThanhToan.XacNhanThu(f.ThuThu, MaMoi(), [new TienThu(maKhoan, 100000m)], "Biên nhận");

        // Đã tất toán: dòng kết thúc, sự cố hoàn tất, cuốn chuyển sang sở hữu độc giả.
        Bang<DateOnly?>(f.Ngay, f.Doc<ChiTietMuon>("DM1").NgayKetThucNghiaVu);
        Bang(TrangThaiSuCo.HoanTat, f.Doc<BienBanSuCo>(maSuCo).TrangThai);
        Bang(QuyenSoHuuSach.NguoiDoc, f.Doc<CuonSach>("C1").QuyenSoHuu);

        // Độc giả tìm lại sách và mang đến: không nhận trả, không hoàn tiền, không mở lại sự cố.
        f.DatNgay(f.App.Lich.CongNgayMoCua(f.Ngay, 2));
        TuChoi("NHAN_TRA", () => f.App.MuonTra.TraTungCuon(f.ThuThu, MaMoi(), "DM1", "C1",
            f.Chon("C1").PhienBan, f.Ngay, TinhTrangSach.Tot));
        f.MoLai();
        Bang(TrangThaiKhoanThu.DaThuDu, f.Doc<KhoanThu>(maKhoan).TrangThai);
        Bang(false, f.Doc<BienBanSuCo>(maSuCo).DaTimLai);
        Bang(QuyenSoHuuSach.NguoiDoc, f.Doc<CuonSach>("C1").QuyenSoHuu);
    }

    private static void DuyetThanhLyCuonTot()
    {
        using var f = new DuLieu();
        TuChoi("THANH_LY", () => f.App.SuCo.DuyetThanhLy(f.QuanLy, MaMoi(), "C2", "Cũ"));
        Bang(0, f.DocGiaoDich(tx => tx.Kho<PheDuyet>().LayTatCa().Count));
        Bang(TrangThaiCuonSach.SanSang, f.Doc<CuonSach>("C2").TrangThaiLuuThong);
    }

    private static void SauThanhLy()
    {
        using var f = new DuLieu();
        f.App.MuonTra.TraTungCuon(f.ThuThu, MaMoi(), "DM1", "C1",
            f.Chon("C1").PhienBan, f.Ngay, TinhTrangSach.HuNang, "Ảnh sách rách gáy");
        string maDuyet = f.App.SuCo.DuyetThanhLy(f.QuanLy, MaMoi(), "C1", "Không thể sửa");
        f.App.SuCo.ThanhLy(f.ThuThu, MaMoi(), "C1", maDuyet, "Không thể sửa");
        Bang(TrangThaiCuonSach.DaThanhLy, f.Doc<CuonSach>("C1").TrangThaiLuuThong);

        TuChoi("KHONG_THANH_LY", () => f.App.SuCo.ThanhLy(f.ThuThu, MaMoi(), "C1", maDuyet, "Lặp"));
        TuChoi("CHUA_GIAO_DUOC", () => f.App.MuonTra.LapPhieuMuon(f.ThuThu, MaMoi(), "THE2", [f.Chon("C1")]));
        Bang(1, f.DocGiaoDich(tx => tx.Kho<BienBanThanhLy>().LayTatCa().Count));
        Bang(1, f.DocGiaoDich(tx => tx.Kho<PhieuMuon>().LayTatCa().Count));
    }

    private static void Bang<T>(T mongDoi, T thucTe)
    {
        if (!EqualityComparer<T>.Default.Equals(mongDoi, thucTe))
            throw new InvalidOperationException($"Mong đợi {mongDoi}, thực tế {thucTe}.");
    }

    private static void TuChoi(string maLoi, Action thaoTac)
    {
        try
        {
            thaoTac();
        }
        catch (NghiepVuException loi) when (loi.MaLoi == maLoi)
        {
            return;
        }
        catch (NghiepVuException loi)
        {
            throw new InvalidOperationException($"Cần mã lỗi {maLoi}, nhận {loi.MaLoi}.");
        }

        throw new InvalidOperationException($"Cần từ chối với mã lỗi {maLoi}.");
    }

    private sealed class DuLieu : IDisposable
    {
        private readonly string tep = Path.Combine(AppContext.BaseDirectory, $"kiem-thu-bo-sung-{MaMoi()}.json");
        private readonly DongHoThu dongHo = new();
        private readonly List<DateOnly> ngayNghi;
        private readonly IDonViTruongGateway nhaTruong = new DonViTruongGiaLap([
            new("SV1", "Sinh viên 1", LoaiDocGia.SinhVien, true),
            new("SV2", "Sinh viên 2", LoaiDocGia.SinhVien, true)
        ]);

        internal NghiepVuMuon App { get; private set; }
        internal PhienLamViec ThuThu => App.TaiKhoan.DangNhap("thuthu", "Demo123!");
        internal PhienLamViec QuanLy => App.TaiKhoan.DangNhap("quanly", "Demo123!");
        internal DateOnly Ngay => ((IDongHo)dongHo).HomNay;
        internal void DatNgay(DateOnly ngay) => dongHo.BayGio = new(ngay.ToDateTime(new TimeOnly(10, 0)), TimeSpan.FromHours(7));

        internal DuLieu(List<DateOnly>? ngayNghi = null)
        {
            this.ngayNghi = ngayNghi ?? [];
            App = Mo();
            var tx = App.GiaoDich;
            tx.BatDau();
            try
            {
                tx.Kho<NhanVien>().Luu(new("NV1", "Thủ thư", VaiTro.ThuThu));
                tx.Kho<TaiKhoan>().Luu(new("TT", "thuthu", "Demo123!", VaiTro.ThuThu, maNhanVien: "NV1"));
                tx.Kho<NhanVien>().Luu(new("NV2", "Quản lý", VaiTro.QuanLy));
                tx.Kho<TaiKhoan>().Luu(new("QL", "quanly", "Demo123!", VaiTro.QuanLy, maNhanVien: "NV2"));
                for (int i = 1; i <= 2; i++)
                {
                    tx.Kho<DocGia>().Luu(new SinhVien($"DG{i}", $"SV{i}", $"Sinh viên {i}"));
                    tx.Kho<TheThuVien>().Luu(new($"THE{i}", $"DG{i}", Ngay));
                    tx.Kho<TaiKhoan>().Luu(new($"TK{i}", $"docgia{i}", "Demo123!", VaiTro.DocGia,
                        maDocGia: $"DG{i}"));
                }

                tx.Kho<TacGia>().Luu(new("TG1", "Tác giả"));
                tx.Kho<TheLoai>().Luu(new("TL1", "Khoa học"));
                tx.Kho<DauSach>().Luu(new("DS1", "Sách mẫu", "1", "Tiếng Việt", ["TG1"], "TL1"));
                for (int i = 1; i <= 3; i++)
                {
                    var cuon = new CuonSach($"C{i}", "DS1", 100000);
                    if (i == 1)
                        cuon.DanhDauMuon();
                    tx.Kho<CuonSach>().Luu(cuon);
                }

                tx.Kho<PhieuMuon>().Luu(new("PM1", "DG1", Ngay, "NV1", "DU_LIEU_MAU"));
                tx.Kho<ChiTietMuon>().Luu(new("DM1", "PM1", "C1", Ngay,
                    App.Lich.CongNgayMoCua(Ngay, 14), LoaiDocGia.SinhVien));
                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                Dispose();
                throw;
            }
        }

        private NghiepVuMuon Mo() =>
            new(tep, new CauHinhThuVien { NgayNghiDacBiet = ngayNghi }, dongHo, nhaTruong);

        internal void MoLai()
        {
            App.Dispose();
            App = Mo();
        }

        // Trả DM1 trễ soNgay ngày mở cửa, trả về mã khoản phạt.
        internal string TraTre(int soNgay)
        {
            var ngayNhan = App.Lich.CongNgayMoCua(HanGoc, soNgay);
            DatNgay(ngayNhan);
            var kq = App.MuonTra.TraTungCuon(ThuThu, MaMoi(), "DM1", "C1",
                Chon("C1").PhienBan, ngayNhan, TinhTrangSach.Tot);
            Bang(soNgay * 5000m, kq.TienPhat);
            return kq.MaKhoanPhat!;
        }

        internal PhienLamViec DocGia(int so) => App.TaiKhoan.DangNhap($"docgia{so}", "Demo123!");
        internal CuonMuon Chon(string ma) => new(ma, Doc<CuonSach>(ma).PhienBanDuLieu);
        internal T Doc<T>(string ma) where T : class =>
            DocGiaoDich(tx => BatBuoc(tx.Kho<T>().LayTheoMa(ma), ma));

        internal T DocGiaoDich<T>(Func<ITransactionManager, T> doc)
        {
            var tx = App.GiaoDich;
            tx.BatDau();
            try { return doc(tx); }
            finally { tx.Rollback(); }
        }

        public void Dispose()
        {
            App.Dispose();
            File.Delete(tep);
            File.Delete(tep + ".bak");
            File.Delete(tep + ".lock");
        }
    }

    private sealed class DongHoThu : IDongHo
    {
        public DateTimeOffset BayGio { get; set; } = new(2026, 11, 23, 10, 0, 0, TimeSpan.FromHours(7));
    }
}
