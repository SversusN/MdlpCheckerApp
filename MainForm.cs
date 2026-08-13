using MdlpCheckerApp.Models;
using MdlpCheckerApp.Services;
using System.ComponentModel;
using System.Text;

namespace MdlpCheckerApp;

public partial class MainForm : Form
{
    private TextBox _inputTextBox = null!;
    private Button _checkButton = null!;
    private Button _clearButton = null!;
    private Button _saveCsvButton = null!;
    private DataGridView _resultsGrid = null!;
    private Label _statusLabel = null!;
    private ProgressBar _progressBar = null!;
    private Label _threadsLabel = null!;
    private NumericUpDown _threadsNumeric = null!;
    private TextBox _jsonTextBox = null!;
    private SplitContainer _splitContainer = null!;

    private readonly BindingList<CheckResult> _results = new();
    private readonly MdlpApiClient _apiClient = new();
    private CancellationTokenSource? _cts;

    public MainForm()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        Text = "Проверка КИЗ (МДЛП)";
        Size = new Size(1400, 800);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 600);
        Font = new Font("Segoe UI", 9f);

        // --- Top panel with input ---
        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 160,
            Padding = new Padding(12)
        };

        var inputLabel = new Label
        {
            Text = "Вставьте КИЗ (каждый с новой строки). Символ GS внутри кода не трогается:",
            Location = new Point(12, 9),
            AutoSize = true
        };

        _inputTextBox = new TextBox
        {
            Location = new Point(12, 32),
            Size = new Size(topPanel.Width - 36, 100),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 10f),
            AcceptsReturn = true
        };

        topPanel.Controls.Add(inputLabel);
        topPanel.Controls.Add(_inputTextBox);

        // --- Buttons panel ---
        var buttonsPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(12, 6, 12, 6)
        };

        _checkButton = new Button
        {
            Text = "Проверить",
            Location = new Point(12, 6),
            Size = new Size(120, 30)
        };
        _checkButton.Click += OnCheckClick;

        _clearButton = new Button
        {
            Text = "Очистить",
            Location = new Point(142, 6),
            Size = new Size(120, 30)
        };
        _clearButton.Click += OnClearClick;

        _saveCsvButton = new Button
        {
            Text = "Сохранить CSV",
            Location = new Point(272, 6),
            Size = new Size(130, 30),
            Enabled = false
        };
        _saveCsvButton.Click += OnSaveCsvClick;

        _threadsLabel = new Label
        {
            Text = "Потоки:",
            AutoSize = true
        };

        _threadsNumeric = new NumericUpDown
        {
            Size = new Size(55, 24),
            Minimum = 1,
            Maximum = 20,
            Value = 5
        };

        _progressBar = new ProgressBar
        {
            Location = new Point(535, 10),
            Size = new Size(300, 20),
            Minimum = 0,
            Maximum = 100,
            Visible = false
        };

        _statusLabel = new Label
        {
            Location = new Point(845, 12),
            AutoSize = true,
            Text = "Готово"
        };

        buttonsPanel.Controls.Add(_checkButton);
        buttonsPanel.Controls.Add(_clearButton);
        buttonsPanel.Controls.Add(_saveCsvButton);
        buttonsPanel.Controls.Add(_threadsLabel);
        buttonsPanel.Controls.Add(_threadsNumeric);
        buttonsPanel.Controls.Add(_progressBar);
        buttonsPanel.Controls.Add(_statusLabel);

        // Настройка потоков — всегда у правого края панели
        void LayoutThreadsControl()
        {
            _threadsNumeric.Location = new Point(buttonsPanel.Width - _threadsNumeric.Width - 12, 8);
            _threadsLabel.Location = new Point(_threadsNumeric.Left - _threadsLabel.Width - 4, 11);
        }
        buttonsPanel.Resize += (_, _) => LayoutThreadsControl();
        buttonsPanel.HandleCreated += (_, _) => LayoutThreadsControl();

        // --- SplitContainer: grid + json ---
        _splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical
        };

        // Left: DataGridView
        _resultsGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BackgroundColor = SystemColors.Window
        };

        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Sgtin", HeaderText = "SGTIN", Width = 190 });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ProductName", HeaderText = "Название", Width = 240 });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Status", HeaderText = "Статус", Width = 180 });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "OuterStatus", HeaderText = "Внешний статус", Width = 140 });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "WrongDocs", HeaderText = "wrongDocs", Width = 70 });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "RawStatus", HeaderText = "Исходный статус", Width = 130 });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "SalePoint", HeaderText = "Место продажи", Width = 220 });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Cis", HeaderText = "Код (CIS)", Width = 260 });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Error", HeaderText = "Ошибка", Width = 160 });

        _resultsGrid.DataSource = _results;
        _resultsGrid.SelectionChanged += OnGridSelectionChanged;

        _splitContainer.Panel1.Controls.Add(_resultsGrid);

        // Right: JSON panel
        var jsonGroup = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = "Сырой ответ API (JSON)",
            Padding = new Padding(6)
        };

        _jsonTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Both,
            ReadOnly = true,
            Font = new Font("Consolas", 9.75f),
            WordWrap = false,
            BackColor = SystemColors.Window
        };

        jsonGroup.Controls.Add(_jsonTextBox);
        _splitContainer.Panel2.Controls.Add(jsonGroup);

        // --- Assemble ---
        Controls.Add(_splitContainer);
        Controls.Add(buttonsPanel);
        Controls.Add(topPanel);

        Load += MainForm_Load;
    }

    private void MainForm_Load(object? sender, EventArgs e)
    {
        _splitContainer.SplitterDistance = (int)(_splitContainer.Width * 0.65);
        _splitContainer.Panel1MinSize = 300;
        _splitContainer.Panel2MinSize = 250;
    }

    private void OnGridSelectionChanged(object? sender, EventArgs e)
    {
        if (_resultsGrid.SelectedRows.Count == 0)
        {
            _jsonTextBox.Text = "";
            return;
        }

        var row = _resultsGrid.SelectedRows[0];
        if (row.DataBoundItem is CheckResult result)
        {
            _jsonTextBox.Text = result.RawJson;
        }
        else
        {
            _jsonTextBox.Text = "";
        }
    }

    private async void OnCheckClick(object? sender, EventArgs e)
    {
        var codes = CisParser.SplitCis(_inputTextBox.Text);
        if (codes.Count == 0)
        {
            MessageBox.Show("Не найдено ни одного КИЗ. Вставьте коды, каждый с новой строки.",
                "Нет данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _results.Clear();
        _jsonTextBox.Text = "";
        _saveCsvButton.Enabled = false;
        _checkButton.Enabled = false;
        _clearButton.Enabled = false;
        _progressBar.Visible = true;
        _progressBar.Maximum = codes.Count;
        _progressBar.Value = 0;
        _cts = new CancellationTokenSource();

        var progress = new Progress<int>(value =>
        {
            _progressBar.Value = Math.Min(value, _progressBar.Maximum);
            _statusLabel.Text = $"Обработано {value} из {codes.Count}...";
        });

        _threadsNumeric.Enabled = false;

        try
        {
            var results = await _apiClient.CheckManyAsync(
                codes, (int)_threadsNumeric.Value, progress, _cts.Token);

            foreach (var result in results)
                _results.Add(result);

            _statusLabel.Text = $"Готово. Обработано: {results.Count}.";
            _saveCsvButton.Enabled = _results.Count > 0;
        }
        catch (OperationCanceledException)
        {
            _statusLabel.Text = "Отменено пользователем.";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при выполнении: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _statusLabel.Text = "Ошибка.";
        }
        finally
        {
            _checkButton.Enabled = true;
            _clearButton.Enabled = true;
            _threadsNumeric.Enabled = true;
            _progressBar.Visible = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void OnClearClick(object? sender, EventArgs e)
    {
        _cts?.Cancel();
        _inputTextBox.Clear();
        _results.Clear();
        _jsonTextBox.Text = "";
        _statusLabel.Text = "Готово";
        _saveCsvButton.Enabled = false;
    }

    private void OnSaveCsvClick(object? sender, EventArgs e)
    {
        if (_results.Count == 0) return;

        using var sfd = new SaveFileDialog
        {
            Filter = "CSV файлы (*.csv)|*.csv",
            FileName = $"check_results_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };

        if (sfd.ShowDialog() != DialogResult.OK) return;

        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("SGTIN;Название;Статус;Внешний статус;wrongDocs;Исходный статус;Место продажи;Код (CIS);Ошибка");

            foreach (var r in _results)
            {
                sb.AppendLine($"{Escape(r.Sgtin)};{Escape(r.ProductName)};{Escape(r.Status)};{Escape(r.OuterStatus)};{Escape(r.WrongDocs)};{Escape(r.RawStatus)};{Escape(r.SalePoint)};{Escape(r.Cis)};{Escape(r.Error)}");
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            var bom = Encoding.UTF8.GetPreamble();
            using var fs = new FileStream(sfd.FileName, FileMode.Create, FileAccess.Write);
            fs.Write(bom, 0, bom.Length);
            fs.Write(bytes, 0, bytes.Length);

            MessageBox.Show($"Файл сохранён:\n{sfd.FileName}", "Сохранено", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string Escape(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (value.Contains(';') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        return value;
    }
}
