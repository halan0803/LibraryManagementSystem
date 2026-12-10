namespace LibraryManagementSystem.WinForms;
static class Program
{
    [STAThread]
    static void Main()
    {
        global::System.Windows.Forms.Application.SetHighDpiMode(HighDpiMode.SystemAware);
        global::System.Windows.Forms.Application.EnableVisualStyles();
        global::System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
        var boot = new AppBootstrapper(AppContext.BaseDirectory);
        var duongDan = Path.Combine(AppContext.BaseDirectory, "Data", "demo-thu-vien.json");

        using var nghiepVu = KhoiTaoDemo.Mo(boot, duongDan);
        global::System.Windows.Forms.Application.Run(new FrmDangNhap(nghiepVu));
    }    
}