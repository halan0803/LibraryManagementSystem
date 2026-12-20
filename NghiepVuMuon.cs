using LibraryManagementSystem.Application.Observers;
using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Services;
using LibraryManagementSystem.Domain.Strategies;
using LibraryManagementSystem.Infrastructure.Configuration;
using LibraryManagementSystem.Infrastructure.Logging;
using LibraryManagementSystem.Infrastructure.Notifications;
using LibraryManagementSystem.Infrastructure.Persistence;

namespace LibraryManagementSystem;

public sealed class NghiepVuMuon : IDisposable
{
    private readonly JsonDataStore khoDuLieu;

    public ITransactionManager GiaoDich { get; }
    public ILichMoCua Lich { get; }
    public TaiKhoanService TaiKhoan { get; }
    public TheService The { get; }
    public HangChoService HangCho { get; }
    public KhoSachService KhoSach { get; }
    public MuonTraService MuonTra { get; }
    public GiaHanService GiaHan { get; }
    public ThanhToanService ThanhToan { get; }
    public SuCoService SuCo { get; }
    public TraCuuThongKeService TraCuuThongKe { get; }
    public SachService Sach { get; }
    public HoSoService HoSo { get; }
    public ThongBaoObserver ThongBao { get; }

    internal NghiepVuMuon(string duongDan, CauHinhThuVien cauHinh, IDongHo dongHo,
        IDonViTruongGateway nhaTruong)
    {
        khoDuLieu = new JsonDataStore(duongDan);
        GiaoDich = new JsonTransactionManager(khoDuLieu);
        Lich = new LichMoCua(cauHinh.NgayNghiDacBiet, cauHinh.GioDongCua);
        TaiKhoan = new TaiKhoanService(GiaoDich);
        var dieuPhoi = new BoDieuPhoi(GiaoDich, dongHo, TaiKhoan);
        TaiKhoan.DieuPhoi = dieuPhoi;
        The = new TheService(dieuPhoi, nhaTruong);
        HangCho = new HangChoService(dieuPhoi, Lich);
        Sach = new SachService(dieuPhoi, HangCho);
        HoSo = new HoSoService(dieuPhoi, HangCho);
        KhoSach = new KhoSachService(dieuPhoi, HangCho);
        var phat = new PhatTheoNgay(cauHinh.DonGiaPhat);
        MuonTra = new MuonTraService(dieuPhoi, Lich, KhoSach, HangCho, phat);
        ThanhToan = new ThanhToanService(dieuPhoi, Lich, phat);
        SuCo = new SuCoService(dieuPhoi, HangCho, Lich, phat);
        TraCuuThongKe = new TraCuuThongKeService(dieuPhoi, Lich, phat);
        GiaHan = new GiaHanService(dieuPhoi, Lich);

        var suKien = new ThuVienEventPublisher(GiaoDich);
        suKien.DangKy(new NhatKyObserver(new NhatKyService(GiaoDich)));
        ThongBao = new ThongBaoObserver(dieuPhoi, new ThongBaoTrongHeThong(GiaoDich), Lich);
        suKien.DangKy(ThongBao);
        dieuPhoi.SauCommit = suKien.XuLyTonDong;
    }

    public void Dispose() => khoDuLieu.Dispose();
}