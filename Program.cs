
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Drawing;
using System.Windows.Forms;

namespace LisaAI;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new LisaForm());
    }
}

sealed class LisaSettings
{
    public string Provider { get; set; } = "Ollama Cloud";
    public string CloudModel { get; set; } = "gemma4:31b";
    public string LocalModel { get; set; } = "llama3.2:1b";
    public string CustomBaseUrl { get; set; } = "https://api.openai.com/v1";
    public string CustomModel { get; set; } = "gpt-4o-mini";
    public bool SpeakReplies { get; set; } = false;
}

sealed class ChatMessage
{
    public string role { get; set; } = "user";
    public string content { get; set; } = "";
}

sealed class LisaForm : Form
{
    static readonly Color Back = Color.FromArgb(7, 13, 29);
    static readonly Color Panel = Color.FromArgb(13, 24, 47);
    static readonly Color Panel2 = Color.FromArgb(18, 34, 62);
    static readonly Color Cyan = Color.FromArgb(0, 220, 255);
    static readonly Color Muted = Color.FromArgb(142, 164, 194);

    static readonly string AppDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "LisaAI");

    static readonly string SettingsPath = Path.Combine(AppDir, "settings.json");
    static readonly string MemoryPath = Path.Combine(AppDir, "memory.txt");

    readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(100) };
    readonly LisaSettings settings;
    readonly List<ChatMessage> history = new();
    readonly RichTextBox chat = new();
    readonly TextBox prompt = new();
    readonly Label status = new();
    readonly Button send = new();

    string sessionApiKey = "";
    bool busy = false;

    public LisaForm()
    {
        Directory.CreateDirectory(AppDir);
        settings = LoadSettings();

        Text = "LISA AI";
        Width = 1040;
        Height = 760;
        MinimumSize = new Size(760, 560);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Back;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);

        BuildUi();

        AddLine("LISA", "Hello! I'm Lisa. Choose a provider in Settings, then ask me something.");
        AddLine("SYSTEM", "Cloud is selected by default to keep memory use low on this PC.");

        UpdateStatus();
    }

    LisaSettings LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                return JsonSerializer.Deserialize<LisaSettings>(
                    File.ReadAllText(SettingsPath)) ?? new();
            }
        }
        catch { }

        return new();
    }

    void SaveSettings()
    {
        // API keys are deliberately not written to disk.
        File.WriteAllText(
            SettingsPath,
            JsonSerializer.Serialize(settings,
                new JsonSerializerOptions { WriteIndented = true }));
    }

    void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(18),
            BackColor = Back
        };

        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));

        Controls.Add(root);

        var header = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Back
        };

        root.Controls.Add(header, 0, 0);

        var orb = new Panel
        {
            Width = 48,
            Height = 48,
            Left = 0,
            Top = 8,
            BackColor = Color.FromArgb(0, 100, 140)
        };

        orb.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode =
                System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            using var b = new SolidBrush(Color.FromArgb(30, 220, 255));
            e.Graphics.FillEllipse(b, 2, 2, 44, 44);

            using var p = new Pen(Color.FromArgb(160, 245, 255), 2);
            e.Graphics.DrawEllipse(p, 7, 7, 34, 34);
        };

        header.Controls.Add(orb);

        var title = new Label
        {
            Text = "LISA AI",
            Left = 62,
            Top = 7,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 18),
            ForeColor = Color.White
        };

        header.Controls.Add(title);

        var subtitle = new Label
        {
            Text = "PERSONAL DESKTOP ASSISTANT  •  LIGHTWEIGHT MODE",
            Left = 64,
            Top = 42,
            AutoSize = true,
            Font = new Font("Segoe UI", 8),
            ForeColor = Muted
        };

        header.Controls.Add(subtitle);

        var settingsButton = MakeButton("SETTINGS", 112, 40);
        settingsButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        settingsButton.Left = header.Width - settingsButton.Width;
        settingsButton.Top = 14;

        header.Resize += (_, _) =>
            settingsButton.Left = header.Width - settingsButton.Width;

        settingsButton.Click += (_, _) => OpenSettings();
        header.Controls.Add(settingsButton);

        var chatPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Panel,
            Padding = new Padding(14)
        };

        root.Controls.Add(chatPanel, 0, 1);

        chat.Dock = DockStyle.Fill;
        chat.ReadOnly = true;
        chat.BorderStyle = BorderStyle.None;
        chat.BackColor = Panel;
        chat.ForeColor = Color.FromArgb(226, 238, 255);
        chat.Font = new Font("Segoe UI", 10.5f);
        chat.ScrollBars = RichTextBoxScrollBars.Vertical;

        chatPanel.Controls.Add(chat);

        var bottom = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Back,
            Padding = new Padding(0, 10, 0, 0)
        };

        bottom.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        bottom.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 124));

        bottom.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        bottom.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 22));

        root.Controls.Add(bottom, 0, 2);

        prompt.Dock = DockStyle.Fill;
        prompt.Multiline = true;
        prompt.AcceptsReturn = true;
        prompt.BorderStyle = BorderStyle.FixedSingle;
        prompt.BackColor = Panel2;
        prompt.ForeColor = Color.White;
        prompt.Font = new Font("Segoe UI", 11);

        prompt.PlaceholderText =
            "Message Lisa…  (Enter to send, Shift+Enter for a new line)";

        prompt.KeyDown += Prompt_KeyDown;
        bottom.Controls.Add(prompt, 0, 0);

        send = MakeButton("SEND  ➤", 112, 48);
        send.Dock = DockStyle.Fill;
        send.Click += async (_, _) => await SendMessage();

        bottom.Controls.Add(send, 1, 0);

        status.Text = "Ready";
        status.ForeColor = Muted;
        status.Font = new Font("Segoe UI", 8.5f);
        status.Dock = DockStyle.Fill;
        status.TextAlign = ContentAlignment.MiddleLeft;

        bottom.Controls.Add(status, 0, 1);

        var hint = new Label
        {
            Text = "LOCAL COMMANDS: calculator • notepad • files",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 8)
        };

        bottom.Controls.Add(hint, 1, 1);
    }

    Button MakeButton(string text, int width, int height)
    {
        return new Button
        {
            Text = text,
            Width = width,
            Height = height,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(0, 126, 165),
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9),
            Cursor = Cursors.Hand
        }.Also(b =>
        {
            b.FlatAppearance.BorderColor = Cyan;
            b.FlatAppearance.BorderSize = 1;
        });
    }

    void Prompt_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && !e.Shift)
        {
            e.SuppressKeyPress = true;
            _ = SendMessage();
        }
    }

    void AddLine(string who, string text)
    {
        chat.SelectionStart = chat.TextLength;
        chat.SelectionLength = 0;

        chat.SelectionColor =
            who == "YOU" ? Cyan :
            who == "SYSTEM" ? Muted :
            Color.FromArgb(120, 230, 255);

        chat.SelectionFont = new Font("Segoe UI Semibold", 9.5f);
        chat.AppendText(who + "\r\n");

        chat.SelectionColor = Color.FromArgb(226, 238, 255);
        chat.SelectionFont = new Font("Segoe UI", 10.5f);
        chat.AppendText(text + "\r\n\r\n");

        chat.SelectionStart = chat.TextLength;
        chat.ScrollToCaret();
    }

    // FIXED: Uses a separate variable instead of nested
    // conditional expressions inside string interpolation.
    void UpdateStatus()
    {
        string model;

        if (settings.Provider == "Ollama Local")
        {
            model = settings.LocalModel;
        }
        else if (settings.Provider == "Ollama Cloud")
        {
            model = settings.CloudModel;
        }
        else
        {
            model = settings.CustomModel;
        }

        status.Text =
            $"READY  •  {settings.Provider.ToUpperInvariant()}  •  {model}";
    }

    void OpenSettings()
    {
        using var f = new SettingsForm(settings, sessionApiKey);

        if (f.ShowDialog(this) == DialogResult.OK)
        {
            settings.Provider = f.Provider;
            settings.CloudModel = f.CloudModel;
            settings.LocalModel = f.LocalModel;
            settings.CustomBaseUrl = f.CustomBaseUrl;
            settings.CustomModel = f.CustomModel;
            settings.SpeakReplies = f.SpeakReplies;

            sessionApiKey = f.ApiKey;

            SaveSettings();
            UpdateStatus();

            AddLine(
                "SYSTEM",
                $"Provider set to {settings.Provider}. API keys stay in memory only and are not saved to disk.");
        }
    }

    async Task SendMessage()
    {
        if (busy) return;

        string text = prompt.Text.Trim();
        if (text.Length == 0) return;

        prompt.Clear();
        AddLine("YOU", text);

        if (HandleLocalCommand(text)) return;

        history.Add(new ChatMessage
        {
            role = "user",
            content = text
        });

        busy = true;
        send.Enabled = false;
        status.Text = "Lisa is thinking…";

        try
        {
            string answer = await AskProvider();

            history.Add(new ChatMessage
            {
                role = "assistant",
                content = answer
            });

            AddLine("LISA", answer);

            if (settings.SpeakReplies)
                Speak(answer);
        }
        catch (TaskCanceledException)
        {
            AddLine(
                "SYSTEM",
                "The request timed out. Check your connection and try again.");
        }
        catch (HttpRequestException ex)
        {
            AddLine(
                "SYSTEM",
                "Connection failed: " + ex.Message +
                "\r\nCheck the provider URL, API key, model name, and internet connection.");
        }
        catch (Exception ex)
        {
            AddLine("SYSTEM", "Something went wrong: " + ex.Message);
        }
        finally
        {
            busy = false;
            send.Enabled = true;
            UpdateStatus();
            prompt.Focus();
        }
    }

    bool HandleLocalCommand(string text)
    {
        string t = text.Trim().ToLowerInvariant();

        string? target = t switch
        {
            "open calculator" or "calculator" => "calc.exe",
            "open notepad" or "notepad" => "notepad.exe",
            "open files" or "open file explorer" or "file explorer" => "explorer.exe",
            _ => null
        };

        if (target == null)
            return false;

        try
        {
            Process.Start(new ProcessStartInfo(target)
            {
                UseShellExecute = true
            });

            AddLine(
                "LISA",
                "Opened " +
                (target == "calc.exe" ? "Calculator" :
                 target == "notepad.exe" ? "Notepad" :
                 "File Explorer") + ".");
        }
        catch (Exception ex)
        {
            AddLine("SYSTEM", "Could not open that app: " + ex.Message);
        }

        return true;
    }

    async Task<string> AskProvider()
    {
        string baseUrl;
        string model;
        string key = "";

        if (settings.Provider == "Ollama Cloud")
        {
            baseUrl = "https://ollama.com/v1";
            model = settings.CloudModel.Trim();
            key = sessionApiKey;

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new HttpRequestException(
                    "Add your Ollama API key in Settings. Create it in your Ollama account's API keys page.");
            }
        }
        else if (settings.Provider == "Ollama Local")
        {
            baseUrl = "http://localhost:11434/v1";
            model = settings.LocalModel.Trim();
            key = "ollama";
        }
        else
        {
            baseUrl = settings.CustomBaseUrl.Trim().TrimEnd('/');
            model = settings.CustomModel.Trim();
            key = sessionApiKey;

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new HttpRequestException(
                    "Add the API key for your custom provider in Settings.");
            }
        }

        var messages = new List<ChatMessage>
        {
            new()
            {
                role = "system",
                content = "You are Lisa, a helpful, clear, friendly desktop assistant. Be accurate. Do not claim to control the computer unless an action was actually performed. For computer actions, only use the app's explicit safe local commands."
            }
        };

        messages.AddRange(history.TakeLast(16));

        var body = new
        {
            model,
            messages,
            stream = false,
            temperature = 0.7
        };

        using var req = new HttpRequestMessage(
            HttpMethod.Post,
            baseUrl + "/chat/completions");

        req.Content = new StringContent(
            JsonSerializer.Serialize(body),
            Encoding.UTF8,
            "application/json");

        if (!string.IsNullOrWhiteSpace(key))
        {
            req.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", key);
        }

        using var response = await http.SendAsync(req);
        string json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            string detail = json.Length > 700 ? json[..700] : json;

            throw new HttpRequestException(
                $"Provider returned {(int)response.StatusCode} {response.ReasonPhrase}: {detail}");
        }

        using var doc = JsonDocument.Parse(json);

        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString()
            ?? "The model returned an empty response.";
    }

    void Speak(string text)
    {
        try
        {
            var psi = new ProcessStartInfo("powershell.exe")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true
            };

            var p = Process.Start(psi);
            if (p == null) return;

            string safe = text.Replace("'", "''");

            p.StandardInput.WriteLine(
                $"Add-Type -AssemblyName System.Speech; $s=New-Object System.Speech.Synthesis.SpeechSynthesizer; $s.Speak('{safe}');");

            p.StandardInput.WriteLine("exit");
            p.StandardInput.Close();
        }
        catch { }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        http.Dispose();
        base.OnFormClosed(e);
    }
}

sealed class SettingsForm : Form
{
    readonly ComboBox provider = new();
    readonly TextBox cloudModel = new();
    readonly TextBox localModel = new();
    readonly TextBox customUrl = new();
    readonly TextBox customModel = new();
    readonly TextBox apiKey = new();
    readonly CheckBox speak = new();

    public string Provider => provider.Text;
    public string CloudModel => cloudModel.Text.Trim();
    public string LocalModel => localModel.Text.Trim();
    public string CustomBaseUrl => customUrl.Text.Trim();
    public string CustomModel => customModel.Text.Trim();
    public string ApiKey => apiKey.Text.Trim();
    public bool SpeakReplies => speak.Checked;

    public SettingsForm(LisaSettings s, string existingKey)
    {
        Text = "Lisa Settings";
        Size = new Size(620, 590);
        MinimumSize = new Size(580, 560);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(7, 13, 29);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(22),
            ColumnCount = 2,
            RowCount = 9
        };

        layout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 160));

        layout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        Controls.Add(layout);

        AddLabel(layout, "AI PROVIDER", 0);

        provider.DropDownStyle = ComboBoxStyle.DropDownList;

        provider.Items.AddRange(new object[]
        {
            "Ollama Cloud",
            "Ollama Local",
            "Custom OpenAI-compatible"
        });

        provider.SelectedItem = s.Provider;

        if (provider.SelectedIndex < 0)
            provider.SelectedIndex = 0;

        AddControl(layout, provider, 0);

        AddLabel(layout, "CLOUD MODEL", 1);
        cloudModel.Text = s.CloudModel;
        AddControl(layout, cloudModel, 1);

        AddLabel(layout, "LOCAL MODEL", 2);
        localModel.Text = s.LocalModel;
        AddControl(layout, localModel, 2);

        AddLabel(layout, "CUSTOM BASE URL", 3);
        customUrl.Text = s.CustomBaseUrl;
        AddControl(layout, customUrl, 3);

        AddLabel(layout, "CUSTOM MODEL", 4);
        customModel.Text = s.CustomModel;
        AddControl(layout, customModel, 4);

        AddLabel(layout, "API KEY", 5);
        apiKey.Text = existingKey;
        apiKey.UseSystemPasswordChar = true;
        AddControl(layout, apiKey, 5);

        AddLabel(layout, "VOICE", 6);

        speak.Text = "Speak Lisa's replies (optional)";
        speak.Checked = s.SpeakReplies;
        speak.ForeColor = Color.FromArgb(210, 230, 250);

        AddControl(layout, speak, 6);

        var info = new Label
        {
            Text = "Cloud: requires an Ollama API key and internet. Local: requires Ollama installed, running, and a model already downloaded. Lisa will not start Ollama or download models for you. On a 4GB PC, cloud is recommended. Your API key is kept in memory for this session only.",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(150, 174, 205),
            AutoSize = false
        };

        layout.Controls.Add(info, 0, 7);
        layout.SetColumnSpan(info, 2);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft
        };

        var save = new Button
        {
            Text = "SAVE SETTINGS",
            Width = 145,
            Height = 38,
            BackColor = Color.FromArgb(0, 126, 165),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };

        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(Provider))
            {
                MessageBox.Show("Choose a provider.");
                return;
            }

            if (Provider == "Ollama Cloud" &&
                string.IsNullOrWhiteSpace(ApiKey))
            {
                MessageBox.Show("Enter your Ollama API key to use cloud AI.");
                return;
            }

            if (Provider == "Custom OpenAI-compatible" &&
                (string.IsNullOrWhiteSpace(ApiKey) ||
                 string.IsNullOrWhiteSpace(CustomBaseUrl) ||
                 string.IsNullOrWhiteSpace(CustomModel)))
            {
                MessageBox.Show("Enter the custom URL, model and API key.");
                return;
            }

            if (Provider == "Ollama Local" &&
                string.IsNullOrWhiteSpace(LocalModel))
            {
                MessageBox.Show("Enter a local model name.");
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        };

        var cancel = new Button
        {
            Text = "CANCEL",
            Width = 100,
            Height = 38,
            BackColor = Color.FromArgb(25, 42, 68),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            DialogResult = DialogResult.Cancel
        };

        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);

        layout.Controls.Add(buttons, 0, 8);
        layout.SetColumnSpan(buttons, 2);

        AcceptButton = save;
        CancelButton = cancel;
    }

    static void AddLabel(TableLayoutPanel p, string text, int row)
    {
        p.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        p.Controls.Add(new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(0, 220, 255),
            Font = new Font("Segoe UI Semibold", 8.5f)
        }, 0, row);
    }

    static void AddControl(TableLayoutPanel p, Control c, int row)
    {
        c.Dock = DockStyle.Fill;

        if (c is TextBox t)
        {
            t.BackColor = Color.FromArgb(18, 34, 62);
            t.ForeColor = Color.White;
            t.BorderStyle = BorderStyle.FixedSingle;
        }

        if (c is ComboBox cb)
        {
            cb.BackColor = Color.FromArgb(18, 34, 62);
            cb.ForeColor = Color.White;
        }

        p.Controls.Add(c, 1, row);
    }
}

static class ControlExtensions
{
    public static T Also<T>(this T value, Action<T> action)
    {
        action(value);
        return value;
    }
}
