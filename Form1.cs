using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace WebView2LiveDuo
{
    public partial class Form1 : Form
    {
        private readonly WebView2 homeView = new() { Dock = DockStyle.Fill };
        private readonly WebView2 appView = new() { Dock = DockStyle.Fill };
        private readonly Panel appLayer = new() { Dock = DockStyle.Fill, Visible = false, BackColor = Color.FromArgb(246, 245, 251) };
        private readonly Label appTitle = new() { Text = "Galaxy Tab A8", AutoSize = true, ForeColor = Color.FromArgb(35, 35, 43), Font = new Font("Segoe UI", 9, FontStyle.Bold), Anchor = AnchorStyles.Left };
        private readonly Label appStatus = new() { Text = "◉  Wi-Fi                                      100%  ▰", AutoSize = true, ForeColor = Color.FromArgb(75, 75, 83), Font = new Font("Segoe UI", 8), Anchor = AnchorStyles.Right };
        private readonly string shellPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tablet_os.html");

        public Form1()
        {
            InitializeComponent();
            ClientSize = new Size(1280, 800); // Galaxy Tab A8 display ratio: 16:10.
            MinimumSize = new Size(800, 500);
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Galaxy Tab A8 — One UI demo";
            KeyPreview = true;
            KeyDown += Form1_KeyDown;

            Controls.Add(homeView);
            BuildExternalAppLayer();
            Controls.Add(appLayer);
            appLayer.BringToFront();
            homeView.BringToFront();
            Load += Form1_Load;
        }

        private void BuildExternalAppLayer()
        {
            var topBar = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Color.FromArgb(246, 245, 251), Padding = new Padding(16, 0, 16, 0) };
            var bottomBar = new Panel { Dock = DockStyle.Bottom, Height = 48, BackColor = Color.FromArgb(246, 245, 251) };
            var header = new Panel { Dock = DockStyle.Top, Height = 18 };
            var titleRow = new Panel { Dock = DockStyle.Fill };
            var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.Transparent, Padding = new Padding(0, 1, 0, 0) };

            appStatus.Dock = DockStyle.Right;
            appStatus.TextAlign = ContentAlignment.MiddleRight;
            header.Controls.Add(appStatus);
            topBar.Controls.Add(titleRow);
            titleRow.Controls.Add(appTitle);
            appTitle.Dock = DockStyle.Left;

            nav.Controls.Add(CreateNavButton("‹", "Quay lại", (_, _) => GoBackOrHome()));
            nav.Controls.Add(CreateNavButton("⌂", "Màn hình chính", (_, _) => ShowHome()));
            nav.Controls.Add(CreateNavButton("↻", "Tải lại", (_, _) => appView.CoreWebView2?.Reload()));
            foreach (Control control in nav.Controls)
                control.Margin = new Padding(0, 0, 18, 0);
            bottomBar.Controls.Add(nav);

            appLayer.Controls.Add(appView);
            appLayer.Controls.Add(bottomBar);
            appLayer.Controls.Add(topBar);
            topBar.Controls.Add(header);
        }

        private static Button CreateNavButton(string text, string hint, EventHandler onClick)
        {
            var button = new Button
            {
                Text = text,
                AccessibleName = hint,
                Width = 54,
                Height = 42,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(52, 52, 60),
                Font = new Font("Segoe UI Symbol", 18),
                Cursor = Cursors.Hand,
                TabStop = false,
                FlatAppearance = { BorderSize = 0 }
            };
            button.Click += onClick;
            return button;
        }

        private async void Form1_Load(object? sender, EventArgs e)
        {
            try
            {
                await homeView.EnsureCoreWebView2Async();
                await appView.EnsureCoreWebView2Async();
                ConfigureWebView(homeView);
                ConfigureWebView(appView);

                homeView.CoreWebView2.WebMessageReceived += HomeView_WebMessageReceived;
                appView.CoreWebView2.NewWindowRequested += AppView_NewWindowRequested;
                appView.CoreWebView2.DocumentTitleChanged += (_, _) =>
                    appTitle.Text = string.IsNullOrWhiteSpace(appView.CoreWebView2.DocumentTitle)
                        ? "Galaxy Tab A8" : appView.CoreWebView2.DocumentTitle;

                if (File.Exists(shellPath))
                    homeView.CoreWebView2.Navigate(new Uri(shellPath).AbsoluteUri);
                else
                    MessageBox.Show($"Không tìm thấy file giao diện: {shellPath}", "Galaxy Tab A8 demo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể khởi động màn hình mô phỏng: " + ex.Message, "Galaxy Tab A8 demo", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void ConfigureWebView(WebView2 view)
        {
            view.CoreWebView2.Settings.UserAgent = "Mozilla/5.0 (Linux; Android 13; SM-X200) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";
            view.CoreWebView2.Settings.IsScriptEnabled = true;
            view.CoreWebView2.Settings.IsWebMessageEnabled = true;
        }

        private void HomeView_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            var message = e.TryGetWebMessageAsString();
            if (message.StartsWith("open-url:", StringComparison.Ordinal))
            {
                var url = message[9..];
                if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
                    OpenWebsite(uri);
            }
        }

        private void AppView_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
            if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
                OpenWebsite(uri);
        }

        private void OpenWebsite(Uri uri)
        {
            appTitle.Text = uri.Host;
            appView.CoreWebView2.Navigate(uri.AbsoluteUri);
            appLayer.Visible = true;
            appLayer.BringToFront();
            appView.Focus();
        }

        private void GoBackOrHome()
        {
            if (appView.CoreWebView2?.CanGoBack == true)
                appView.CoreWebView2.GoBack();
            else
                ShowHome();
        }

        private void ShowHome()
        {
            appLayer.Visible = false;
            homeView.Visible = true;
            homeView.BringToFront();
            homeView.Focus();
        }

        private void Form1_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && appLayer.Visible)
            {
                ShowHome();
                e.Handled = true;
            }
            else if (e.Alt && e.KeyCode == Keys.Left && appLayer.Visible)
            {
                GoBackOrHome();
                e.Handled = true;
            }
        }
    }

}
