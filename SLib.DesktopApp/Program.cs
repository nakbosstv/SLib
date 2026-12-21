namespace SLib.DesktopApp
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            using var instance = new Mutex(true, "Local\\SLibDesktopApp-" + Environment.UserName, out bool created);
            if (!created) { MessageBox.Show("Ứng dụng đang mở. Hãy sử dụng cửa sổ hiện tại."); return; }
            ApplicationConfiguration.Initialize();
            Application.Run(new FormMain());
        }
    }
}
