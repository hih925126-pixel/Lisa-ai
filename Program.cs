            var psi = new ProcessStartInfo("powershell.exe") {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true
            };
            var p = Process.Start(psi);
            if (p == null) return;
            string safe = text.Replace("'", "''");
            p.StandardInput.WriteLine($"Add-Type -AssemblyName System.Speech; $s=New-Object System.Speech.Synthesis.SpeechSynthesizer; $s.Speak('{safe}');");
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

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22), ColumnCount = 2, RowCount = 9 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(layout);

        AddLabel(layout, "AI PROVIDER", 0);
        provider.DropDownStyle = ComboBoxStyle.DropDownList;
        provider.Items.AddRange(new object[] { "Ollama Cloud", "Ollama Local", "Custom OpenAI-compatible" });
        provider.SelectedItem = s.Provider;
        if (provider.SelectedIndex < 0) provider.SelectedIndex = 0;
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

        var info = new Label {
            Text = "Cloud: requires an Ollama API key and internet. Local: requires Ollama installed, running, and a model already downloaded. Lisa will not start Ollama or download models for you. On a 4GB PC, cloud is recommended. Your API key is kept in memory for this session only.",
            Dock = DockStyle.Fill, ForeColor = Color.FromArgb(150, 174, 205), AutoSize = false
        };
        layout.Controls.Add(info, 0, 7);
        layout.SetColumnSpan(info, 2);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new Button { Text = "SAVE SETTINGS", Width = 145, Height = 38, BackColor = Color.FromArgb(0, 126, 165), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        save.Click += (_, _) => {
            if (string.IsNullOrWhiteSpace(Provider)) { MessageBox.Show("Choose a provider."); return; }
            if (Provider == "Ollama Cloud" && string.IsNullOrWhiteSpace(ApiKey)) { MessageBox.Show("Enter your Ollama API key to use cloud AI."); return; }
            if (Provider == "Custom OpenAI-compatible" && (string.IsNullOrWhiteSpace(ApiKey) || string.IsNullOrWhiteSpace(CustomBaseUrl) || string.IsNullOrWhiteSpace(CustomModel))) { MessageBox.Show("Enter the custom URL, model and API key."); return; }
            if (Provider == "Ollama Local" && string.IsNullOrWhiteSpace(LocalModel)) { MessageBox.Show("Enter a local model name."); return; }
            DialogResult = DialogResult.OK; Close();
        };
        var cancel = new Button { Text = "CANCEL", Width = 100, Height = 38, BackColor = Color.FromArgb(25, 42, 68), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel };
        buttons.Controls.Add(save); buttons.Controls.Add(cancel);
        layout.Controls.Add(buttons, 0, 8); layout.SetColumnSpan(buttons, 2);
        AcceptButton = save; CancelButton = cancel;
    }

    static void AddLabel(TableLayoutPanel p, string text, int row)
    {
        p.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        p.Controls.Add(new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(0, 220, 255), Font = new Font("Segoe UI Semibold", 8.5f) }, 0, row);
    }
    static void AddControl(TableLayoutPanel p, Control c, int row)
    {
        c.Dock = DockStyle.Fill;
        if (c is TextBox t) { t.BackColor = Color.FromArgb(18, 34, 62); t.ForeColor = Color.White; t.BorderStyle = BorderStyle.FixedSingle; }
        if (c is ComboBox cb) { cb.BackColor = Color.FromArgb(18, 34, 62); cb.ForeColor = Color.White; }
        p.Controls.Add(c, 1, row);
    }
}

static class ControlExtensions
{
    public static T Also<T>(this T value, Action<T> action) { action(value); return value; }
}
