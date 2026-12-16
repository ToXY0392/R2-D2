// Local R2: a real Windows program. Starts LM Studio + model + R2 bridge in the background (no console),
// then opens R2 in its own window (Chrome in app mode, Edge as a fallback). Closing the window stops the bridge.
using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Windows.Forms;

class R2 {
  const string MODEL = "ministral-3-14b-instruct-2512";

  static Process Run(string file, string args, string dir, bool wait) {
    var psi = new ProcessStartInfo(file, args);
    psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.WorkingDirectory = dir;
    var p = Process.Start(psi);
    if (wait) p.WaitForExit();
    return p;
  }

  static bool PortOpen(int port) {
    try { using (var c = new TcpClient()) { c.Connect("127.0.0.1", port); return true; } } catch { return false; }
  }

  [STAThread]
  static void Main() {
    string local = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
    string lms = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".lmstudio", "bin", "lms.exe");
    string browser = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
    if (!File.Exists(browser)) browser = @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe";
    if (!File.Exists(browser)) browser = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Google\Chrome\Application\chrome.exe");
    bool chrome = File.Exists(browser);
    string edge = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe";
    if (!File.Exists(edge)) edge = @"C:\Program Files\Microsoft\Edge\Application\msedge.exe";
    if (!chrome) browser = edge;
    try {
      Run(lms, "server start", local, true);
      Run(lms, "load " + MODEL + " --identifier ministral-3-14b --gpu max --context-length 32768 -y", local, true);
      Run("node", "build.js", local, true);
      Process server = null;
      if (!PortOpen(8787)) server = Run("node", "server.js", local, false);
      for (int i = 0; i < 50 && !PortOpen(8787); i++) Thread.Sleep(200);
      string profile = Path.Combine(local, "exe", chrome ? "profil-chrome" : "profil-fenetre");
      var win = Process.Start(new ProcessStartInfo(browser,
        "--app=http://localhost:8787 --user-data-dir=\"" + profile + "\" --window-size=1100,860 --no-first-run") { UseShellExecute = false });
      win.WaitForExit();
      if (server != null && !server.HasExited) server.Kill();
    } catch (Exception e) {
      MessageBox.Show("R2 n'a pas pu démarrer :\n" + e.Message, "R2-D2", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
  }
}
