
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new LisaForm());
    }
}

public class LisaSettings
{
    public string Provider { get; set; } = "AI Horde (Free)";
    public string CloudModel { get; set; } = "gpt-oss:20b-cloud";
    public string LocalModel { get; set; } = "llama3.2";
    public string CustomEndpoint { get; set; } = "https://api.openai.com/v1/chat/completions";
    public string CustomModel { get; set; } = "gpt-4o-mini";
    public bool SpeakReplies { get; set; } = false;
}

public class LisaForm : Form
{
    private readonly HttpClient http = new HttpClient();
    private readonly LisaSettings settings;
    private readonly string settingsPath;

    private string apiKey = "";

    private readonly Color backgroundColor = Color.FromArgb(10, 16, 32);
    private readonly Color panelColor = Color.FromArgb(17, 28, 49);
    private readonly Color cyanColor = Color.FromArgb(0, 220, 255);

    private TextBox chatBox = new TextBox();
    private TextBox messageBox = new TextBox();
    private Label statusLabel = new Label();
    private Button sendButton = new Button();

    public LisaForm()
    {
        Text = "LISA AI";
        Size = new Size(950, 680);
        MinimumSize = new Size(700, 500);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = backgroundColor;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);

        settingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "LisaAI",
            "settings.json"
        );

        settings = LoadSettings();
        if (settings.Provider == "Ollama Cloud" && string.IsNullOrWhiteSpace(apiKey))
            settings.Provider = "AI Horde (Free)";

        BuildInterface();
        UpdateStatus();

        AddMessage("LISA", "Hello! I'm Lisa. How can I help you today?");
    }

    private LisaSettings LoadSettings()
    {
        try
        {
            if (File.Exists(settingsPath))
            {
                string json = File.ReadAllText(settingsPath);
                return JsonSerializer.Deserialize<LisaSettings>(json)
                       ?? new LisaSettings();
            }
        }
        catch { }

        return new LisaSettings();
    }

    private void SaveSettings()
    {
        try
        {
            string? directory = Path.GetDirectoryName(settingsPath);

            if (directory != null)
                Directory.CreateDirectory(directory);

            string json = JsonSerializer.Serialize(settings);
            File.WriteAllText(settingsPath, json);
        }
        catch { }
    }

    private void BuildInterface()
    {
        TableLayoutPanel main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = backgroundColor,
            Padding = new Padding(18)
        };

        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 85));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));

        Controls.Add(main);

        Panel header = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = panelColor
        };

        Label title = new Label
        {
            Text = "L I S A   A I",
            ForeColor = cyanColor,
            Font = new Font("Segoe UI", 23, FontStyle.Bold),
            Location = new Point(18, 8),
            AutoSize = true
        };

        Label subtitle = new Label
        {
            Text = "YOUR PERSONAL AI ASSISTANT",
            ForeColor = Color.LightGray,
            Font = new Font("Segoe UI", 8),
            Location = new Point(22, 51),
            AutoSize = true
        };

        Button settingsButton = MakeButton("SETTINGS", 120);
        settingsButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        settingsButton.Location = new Point(header.Width - 145, 23);
        settingsButton.Click += (s, e) => OpenSettings();

        header.Controls.Add(title);
        header.Controls.Add(subtitle);
        header.Controls.Add(settingsButton);

        header.Resize += (s, e) =>
        {
            settingsButton.Location = new Point(header.Width - 145, 23);
        };

        main.Controls.Add(header, 0, 0);

        chatBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = panelColor,
            ForeColor = Color.White,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 11),
            WordWrap = true,
            Margin = new Padding(0, 12, 0, 12)
        };

        main.Controls.Add(chatBox, 0, 1);

        Panel inputPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = panelColor,
            Padding = new Padding(10)
        };

        messageBox = new TextBox
        {
            Multiline = true,
            AcceptsReturn = false,
            Font = new Font("Segoe UI", 11),
            BackColor = Color.FromArgb(25, 39, 62),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Location = new Point(10, 13),
            Size = new Size(Width - 200, 48),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        messageBox.KeyDown += async (s, e) =>
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                await SendMessage();
            }
        };

        sendButton = MakeButton("SEND", 100);
        sendButton.Location = new Point(Width - 155, 15);
        sendButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        sendButton.Click += async (s, e) => await SendMessage();

        inputPanel.Controls.Add(messageBox);
        inputPanel.Controls.Add(sendButton);

        inputPanel.Resize += (s, e) =>
        {
            messageBox.Width = inputPanel.Width - 145;
            sendButton.Location = new Point(inputPanel.Width - 120, 15);
        };

        main.Controls.Add(inputPanel, 0, 2);

        statusLabel = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = cyanColor,
            Font = new Font("Segoe UI", 9),
            TextAlign = ContentAlignment.MiddleLeft
        };

        main.Controls.Add(statusLabel, 0, 3);
    }

    private Button MakeButton(string text, int width)
    {
        Button button = new Button
        {
            Text = text,
            Width = width,
            Height = 38,
            BackColor = Color.FromArgb(0, 115, 155),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Cursor = Cursors.Hand
        };

        button.FlatAppearance.BorderColor = cyanColor;
        button.FlatAppearance.BorderSize = 1;

        return button;
    }

    private void UpdateStatus()
    {
        string model;

        if (settings.Provider == "AI Horde (Free)")
            model = "Free community models";
        else if (settings.Provider == "Ollama Local")
            model = settings.LocalModel;
        else if (settings.Provider == "Ollama Cloud")
            model = settings.CloudModel;
        else
            model = settings.CustomModel;

        statusLabel.Text = "READY  |  " +
            settings.Provider.ToUpperInvariant() + "  |  " + model;
    }

    private void AddMessage(string speaker, string message)
    {
        if (chatBox.InvokeRequired)
        {
            chatBox.Invoke(new Action(() => AddMessage(speaker, message)));
            return;
        }

        chatBox.AppendText(
            Environment.NewLine +
            speaker + Environment.NewLine +
            message + Environment.NewLine +
            "----------------------------------------" +
            Environment.NewLine
        );
    }

    private async Task SendMessage()
    {
        string message = messageBox.Text.Trim();

        if (message.Length == 0)
            return;

        messageBox.Clear();
        AddMessage("YOU", message);

        if (HandleLocalCommand(message))
            return;

        sendButton.Enabled = false;
        statusLabel.Text = "LISA IS THINKING...";

        try
        {
            string reply = await GetAIResponse(message);
            AddMessage("LISA", reply);

            if (settings.SpeakReplies)
                Speak(reply);

            UpdateStatus();
        }
        catch (Exception ex)
        {
            AddMessage("LISA", "Connection error: " + ex.Message);
            statusLabel.Text = "CONNECTION ERROR";
        }
        finally
        {
            sendButton.Enabled = true;
            messageBox.Focus();
        }
    }

    private bool HandleLocalCommand(string message)
    {
        string command = message.Trim().ToLowerInvariant();

        try
        {
            if (command == "open calculator")
            {
                Process.Start("calc.exe");
                AddMessage("LISA", "Opening Calculator.");
                return true;
            }

            if (command == "open notepad")
            {
                Process.Start("notepad.exe");
                AddMessage("LISA", "Opening Notepad.");
                return true;
            }

            if (command == "open file explorer")
            {
                Process.Start("explorer.exe");
                AddMessage("LISA", "Opening File Explorer.");
                return true;
            }
        }
        catch (Exception ex)
        {
            AddMessage("LISA", "I couldn't open that app: " + ex.Message);
            return true;
        }

        return false;
    }

    private async Task<string> GetAIResponse(string message)
    {
        if (settings.Provider == "AI Horde (Free)")
            return await GetHordeResponse(message);

        string endpoint;
        string model;
        string key = apiKey;

        if (settings.Provider == "Ollama Cloud")
        {
            endpoint = "https://ollama.com/v1/chat/completions";
            model = settings.CloudModel;

            if (string.IsNullOrWhiteSpace(key))
                return "Please open Settings and enter your Ollama Cloud API key.";
        }
        else if (settings.Provider == "Ollama Local")
        {
            endpoint = "http://localhost:11434/v1/chat/completions";
            model = settings.LocalModel;
        }
        else
        {
            endpoint = settings.CustomEndpoint.Trim();
            model = settings.CustomModel;

            if (string.IsNullOrWhiteSpace(endpoint))
                return "Please enter your custom API endpoint in Settings.";
        }

        var payload = new
        {
            model = model,
            messages = new[]
            {
                new
                {
                    role = "system",
                    content = "You are Lisa, a helpful, friendly and professional AI assistant. Give clear, useful and safe answers."
                },
                new
                {
                    role = "user",
                    content = message
                }
            },
            stream = false
        };

        string json = JsonSerializer.Serialize(payload);

        using HttpRequestMessage request =
            new HttpRequestMessage(HttpMethod.Post, endpoint);

        request.Content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json"
        );

        if (!string.IsNullOrWhiteSpace(key))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", key);
        }

        using HttpResponseMessage response =
            await http.SendAsync(request);

        string result = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            return "The AI provider returned an error (" +
                (int)response.StatusCode + "): " + result;
        }

        using JsonDocument document = JsonDocument.Parse(result);

        return document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "I couldn't generate a response.";
    }


    private async Task<string> GetHordeResponse(string message)
    {
        const string modelListUrl = "https://oai.aihorde.net/v1/models";
        const string chatUrl = "https://oai.aihorde.net/v1/chat/completions";

        string[] allowedModels =
        {
            "koboldcpp/Llama-3.2-1B-Instruct",
            "koboldcpp/Llama-3.2-3B"
        };

        try
        {
            using HttpResponseMessage modelResponse = await http.GetAsync(modelListUrl);

            if (!modelResponse.IsSuccessStatusCode)
                return "The free community AI service is temporarily unavailable. Please try again later.";

            string modelListJson = await modelResponse.Content.ReadAsStringAsync();

            using JsonDocument modelDocument = JsonDocument.Parse(modelListJson);

            List<string> availableModels = new List<string>();

            if (modelDocument.RootElement.TryGetProperty("data", out JsonElement data) &&
                data.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in data.EnumerateArray())
                {
                    if (!item.TryGetProperty("id", out JsonElement idElement))
                        continue;

                    string? id = idElement.GetString();

                    if (id == null || Array.IndexOf(allowedModels, id) < 0)
                        continue;

                    int workerCount = 0;

                    if (item.TryGetProperty("x_horde", out JsonElement horde) &&
                        horde.TryGetProperty("workers", out JsonElement workers) &&
                        workers.TryGetInt32(out int currentWorkers))
                    {
                        workerCount = currentWorkers;
                    }
                    else if (item.TryGetProperty("worker_threads", out JsonElement legacyWorkers) &&
                             legacyWorkers.TryGetInt32(out int legacyCount))
                    {
                        workerCount = legacyCount;
                    }

                    if (workerCount > 0)
                        availableModels.Add(id);
                }
            }

            if (availableModels.Count == 0)
                return "LISA's free volunteer AI workers are busy or offline. Please try again in a little while.";

            var payload = new
            {
                models = availableModels,
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "You are LISA AI, a helpful, friendly, age-appropriate general assistant. Help with learning, maths, reasoning, programming and everyday questions. Explain clearly and be honest when uncertain. Do not provide dangerous instructions or explicit sexual content. Do not claim to have performed actions you have not performed. Remind users not to share private information."
                    },
                    new
                    {
                        role = "user",
                        content = message
                    }
                },
                max_tokens = 256,
                temperature = 0.7
            };

            string json = JsonSerializer.Serialize(payload);

            using HttpRequestMessage request = new HttpRequestMessage(
                HttpMethod.Post,
                chatUrl
            );

            request.Content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json"
            );

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", "0000000000");
            request.Headers.Add("X-Title", "LISA AI");

            using HttpResponseMessage response = await http.SendAsync(request);

            string result = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                return "The free AI service could not complete that request (HTTP " +
                    (int)response.StatusCode + "). It may be busy. Please try again.";

            using JsonDocument document = JsonDocument.Parse(result);

            if (document.RootElement.TryGetProperty("choices", out JsonElement choices) &&
                choices.ValueKind == JsonValueKind.Array &&
                choices.GetArrayLength() > 0)
            {
                JsonElement choice = choices[0];

                if (choice.TryGetProperty("message", out JsonElement replyMessage) &&
                    replyMessage.TryGetProperty("content", out JsonElement content))
                {
                    string? reply = content.GetString();

                    if (!string.IsNullOrWhiteSpace(reply))
                        return reply;
                }
            }

            return "The community AI worker returned an empty answer. Please try again.";
        }
        catch (TaskCanceledException)
        {
            return "The free AI queue took too long this time. Please try again.";
        }
        catch (Exception)
        {
            return "Could not reach the free community AI service. Please try again later.";
        }
    }

    private void Speak(string text)
    {
        try
        {
            string safe = text.Replace("'", "''");

            var psi = new ProcessStartInfo("powershell.exe")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true
            };

            var process = Process.Start(psi);

            if (process == null)
                return;

            process.StandardInput.WriteLine(
                "Add-Type -AssemblyName System.Speech; " +
                "$s=New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
                "$s.Speak('" + safe + "');"
            );

            process.StandardInput.WriteLine("exit");
            process.StandardInput.Close();
        }
        catch { }
    }

    private void OpenSettings()
    {
        using SettingsForm form = new SettingsForm(settings, apiKey);

        if (form.ShowDialog(this) == DialogResult.OK)
        {
            settings.Provider = form.Provider;
            settings.CloudModel = form.CloudModel;
            settings.LocalModel = form.LocalModel;
            settings.CustomEndpoint = form.CustomEndpoint;
            settings.CustomModel = form.CustomModel;
            settings.SpeakReplies = form.SpeakReplies;
            apiKey = form.ApiKey;

            SaveSettings();
            UpdateStatus();

            AddMessage("LISA", "Your settings have been updated.");
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        http.Dispose();
        base.OnFormClosed(e);
    }
}

public class SettingsForm : Form
{
    private readonly ComboBox provider = new ComboBox();
    private readonly TextBox cloudModel = new TextBox();
    private readonly TextBox localModel = new TextBox();
    private readonly TextBox customEndpoint = new TextBox();
    private readonly TextBox customModel = new TextBox();
    private readonly TextBox apiKey = new TextBox();
    private readonly CheckBox speak = new CheckBox();

    public string Provider => provider.Text;
    public string CloudModel => cloudModel.Text.Trim();
    public string LocalModel => localModel.Text.Trim();
    public string CustomEndpoint => customEndpoint.Text.Trim();
    public string CustomModel => customModel.Text.Trim();
    public string ApiKey => apiKey.Text.Trim();
    public bool SpeakReplies => speak.Checked;

    public SettingsForm(LisaSettings current, string currentKey)
    {
        Text = "Lisa AI Settings";
        Size = new Size(540, 570);
        MinimumSize = new Size(540, 570);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(10, 16, 32);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);

        int y = 20;

        AddLabel("AI PROVIDER", ref y);

        provider.DropDownStyle = ComboBoxStyle.DropDownList;
        provider.Items.AddRange(new object[]
        {
            "AI Horde (Free)",
            "Ollama Cloud",
            "Ollama Local",
            "Custom OpenAI-compatible API"
        });

        provider.SelectedItem = current.Provider;

        if (provider.SelectedIndex < 0)
            provider.SelectedIndex = 0;

        AddControl(provider, ref y);

        AddLabel("OLLAMA CLOUD MODEL", ref y);
        cloudModel.Text = current.CloudModel;
        AddControl(cloudModel, ref y);

        AddLabel("LOCAL OLLAMA MODEL", ref y);
        localModel.Text = current.LocalModel;
        AddControl(localModel, ref y);

        AddLabel("CUSTOM API ENDPOINT", ref y);
        customEndpoint.Text = current.CustomEndpoint;
        AddControl(customEndpoint, ref y);

        AddLabel("CUSTOM MODEL NAME", ref y);
        customModel.Text = current.CustomModel;
        AddControl(customModel, ref y);

        AddLabel("OPTIONAL API KEY (OTHER PROVIDERS ONLY)", ref y);
        apiKey.Text = currentKey;
        apiKey.UseSystemPasswordChar = true;
        AddControl(apiKey, ref y);

        speak.Text = "Enable spoken replies";
        speak.Checked = current.SpeakReplies;
        speak.ForeColor = Color.White;
        speak.BackColor = Color.FromArgb(10, 16, 32);
        speak.AutoSize = true;
        speak.Location = new Point(25, y + 8);
        Controls.Add(speak);
        y += 45;

        Button save = new Button
        {
            Text = "SAVE SETTINGS",
            Location = new Point(25, y),
            Size = new Size(180, 40),
            BackColor = Color.FromArgb(0, 115, 155),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };

        save.Click += (s, e) =>
        {
            DialogResult = DialogResult.OK;
            Close();
        };

        Controls.Add(save);

        Button cancel = new Button
        {
            Text = "CANCEL",
            Location = new Point(220, y),
            Size = new Size(120, 40),
            BackColor = Color.FromArgb(35, 45, 65),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };

        cancel.Click += (s, e) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        Controls.Add(cancel);
    }

    private void AddLabel(string text, ref int y)
    {
        Label label = new Label
        {
            Text = text,
            Location = new Point(25, y),
            AutoSize = true,
            ForeColor = Color.FromArgb(0, 220, 255),
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        };

        Controls.Add(label);
        y += 23;
    }

    private void AddControl(Control control, ref int y)
    {
        control.Location = new Point(25, y);
        control.Size = new Size(465, 30);
        control.BackColor = Color.FromArgb(25, 39, 62);
        control.ForeColor = Color.White;

        Controls.Add(control);
        y += 43;
    }
}
