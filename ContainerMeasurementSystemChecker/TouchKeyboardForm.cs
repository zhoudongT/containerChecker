using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Windows.Forms;

namespace ContainerMeasurementSystem
{
    /// <summary>指定触屏键盘使用数字布局或完整文本布局。</summary>
    public enum TouchKeyboardMode
    {
        Numeric,
        Full,
        IpPort
    }

    /// <summary>为工业触摸屏提供大按键数字及文本输入。</summary>
    public sealed class TouchKeyboardForm : Form
    {
        private static readonly Color SurfaceColor = Color.White;
        private static readonly Color CanvasColor = Color.FromArgb(245, 247, 250);
        private static readonly Color TextColor = Color.FromArgb(31, 41, 55);
        private static readonly Color MutedButtonColor = Color.FromArgb(226, 232, 240);
        private static readonly Color PrimaryColor = Color.FromArgb(86, 98, 197);
        private static readonly Color ErrorColor = Color.FromArgb(220, 38, 38);
        private const string BackspaceKey = "Backspace";
        private const string ClearKey = "Clear";
        private const string ToggleSignKey = "ToggleSign";
        private const string CancelKey = "Cancel";
        private const string ConfirmKey = "Confirm";

        private readonly TouchKeyboardMode _mode;
        private readonly bool _allowDecimal;
        private readonly bool _allowNegative;
        private readonly decimal? _minimum;
        private readonly decimal? _maximum;
        private readonly TextBox _display;
        private readonly Label _errorLabel;
        private readonly Dictionary<Button, string> _letterButtons;
        private bool _shiftEnabled;
        private Button _shiftButton;

        /// <summary>创建指定模式的触屏键盘，并准备当前值与可选数值边界。</summary>
        private TouchKeyboardForm(
            string title,
            string initialValue,
            TouchKeyboardMode mode,
            bool allowDecimal,
            decimal? minimum,
            decimal? maximum)
        {
            _mode = mode;
            _allowDecimal = allowDecimal;
            _minimum = minimum;
            _maximum = maximum;
            _allowNegative = !minimum.HasValue || minimum.Value < 0M;
            _letterButtons = new Dictionary<Button, string>();

            Text = title;
            Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
            BackColor = CanvasColor;
            ForeColor = TextColor;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = mode == TouchKeyboardMode.Numeric
                ? new Size(430, 430)
                : mode == TouchKeyboardMode.IpPort
                    ? new Size(680, 458)
                    : new Size(860, 430);
            Padding = new Padding(18);

            TableLayoutPanel rootLayout = new TableLayoutPanel();
            rootLayout.ColumnCount = 1;
            rootLayout.RowCount = 4;
            rootLayout.Dock = DockStyle.Fill;
            rootLayout.BackColor = CanvasColor;
            rootLayout.RowStyles.Add(new RowStyle(
                SizeType.Absolute,
                mode == TouchKeyboardMode.IpPort ? 68F : 44F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Label headerLabel = new Label();
            headerLabel.AutoEllipsis = true;
            headerLabel.Dock = DockStyle.Fill;
            headerLabel.Font = new Font(
                "Microsoft YaHei UI",
                mode == TouchKeyboardMode.IpPort ? 11F : 15F,
                FontStyle.Bold);
            headerLabel.ForeColor = TextColor;
            headerLabel.Text = BuildHeaderText(title, mode, minimum, maximum);
            headerLabel.TextAlign = ContentAlignment.MiddleLeft;

            _display = new TextBox();
            _display.BorderStyle = BorderStyle.FixedSingle;
            _display.Dock = DockStyle.Fill;
            _display.Font = new Font("Microsoft YaHei UI", 21F, FontStyle.Bold);
            _display.ForeColor = TextColor;
            _display.BackColor = SurfaceColor;
            _display.Text = initialValue ?? string.Empty;
            _display.TextAlign = mode == TouchKeyboardMode.Numeric
                ? HorizontalAlignment.Right
                : HorizontalAlignment.Left;
            _display.Margin = new Padding(0, 4, 0, 4);

            _errorLabel = new Label();
            _errorLabel.Dock = DockStyle.Fill;
            _errorLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular);
            _errorLabel.ForeColor = ErrorColor;
            _errorLabel.TextAlign = ContentAlignment.MiddleLeft;

            rootLayout.Controls.Add(headerLabel, 0, 0);
            rootLayout.Controls.Add(_display, 0, 1);
            rootLayout.Controls.Add(_errorLabel, 0, 2);
            Control keyboard;
            if (mode == TouchKeyboardMode.Numeric)
            {
                keyboard = BuildNumericKeyboard();
            }
            else if (mode == TouchKeyboardMode.IpPort)
            {
                keyboard = BuildIpPortKeyboard();
            }
            else
            {
                keyboard = BuildFullKeyboard();
            }

            rootLayout.Controls.Add(keyboard, 0, 3);
            Controls.Add(rootLayout);

            Shown += delegate
            {
                _display.Focus();
                _display.SelectionStart = _display.TextLength;
            };
        }

        /// <summary>获取用户点击“确定”时提交的文本。</summary>
        public string ResultText { get; private set; }

        /// <summary>显示模态触屏键盘；确定返回 true，取消返回 false。</summary>
        public static bool ShowKeyboard(
            IWin32Window owner,
            string title,
            string initialValue,
            TouchKeyboardMode mode,
            bool allowDecimal,
            decimal? min,
            decimal? max,
            out string result)
        {
            using (TouchKeyboardForm keyboard = new TouchKeyboardForm(
                title,
                initialValue,
                mode,
                allowDecimal,
                min,
                max))
            {
                DialogResult dialogResult = owner == null
                    ? keyboard.ShowDialog()
                    : keyboard.ShowDialog(owner);
                result = keyboard.ResultText;
                return dialogResult == DialogResult.OK;
            }
        }

        /// <summary>严格校验可选 IPv4:Port，并返回去除前导零后的规范地址。</summary>
        public static bool TryValidateIpPort(string input, out string normalized)
        {
            normalized = string.Empty;
            if (string.IsNullOrWhiteSpace(input))
            {
                return true;
            }

            for (int index = 0; index < input.Length; index++)
            {
                if (char.IsWhiteSpace(input[index]))
                {
                    return false;
                }
            }

            string[] addressParts = input.Split(':');
            if (addressParts.Length != 2)
            {
                return false;
            }

            string[] octetParts = addressParts[0].Split('.');
            if (octetParts.Length != 4)
            {
                return false;
            }

            int[] octets = new int[4];
            for (int index = 0; index < octetParts.Length; index++)
            {
                string octetText = octetParts[index];
                if (!ContainsOnlyAsciiDigits(octetText)
                    || !int.TryParse(octetText, NumberStyles.None, CultureInfo.InvariantCulture, out octets[index])
                    || octets[index] < 0
                    || octets[index] > 255)
                {
                    return false;
                }
            }

            string portText = addressParts[1];
            int port;
            if (!ContainsOnlyAsciiDigits(portText)
                || !int.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out port)
                || port < 1
                || port > 65535)
            {
                return false;
            }

            string normalizedHost = string.Format(
                CultureInfo.InvariantCulture,
                "{0}.{1}.{2}.{3}",
                octets[0],
                octets[1],
                octets[2],
                octets[3]);
            IPAddress ipAddress;
            if (!IPAddress.TryParse(normalizedHost, out ipAddress)
                || ipAddress.AddressFamily != AddressFamily.InterNetwork)
            {
                return false;
            }

            normalized = ipAddress + ":" + port.ToString(CultureInfo.InvariantCulture);
            return true;
        }

        /// <summary>判断文本是否由一个或多个 ASCII 数字组成，拒绝符号和本地化数字。</summary>
        private static bool ContainsOnlyAsciiDigits(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            for (int index = 0; index < text.Length; index++)
            {
                if (text[index] < '0' || text[index] > '9')
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>按键盘模式生成格式说明或本地化数值范围标题。</summary>
        private static string BuildHeaderText(
            string title,
            TouchKeyboardMode mode,
            decimal? minimum,
            decimal? maximum)
        {
            if (mode == TouchKeyboardMode.IpPort)
            {
                return title + Environment.NewLine + LanguageManager.GetText("TouchKeyboard.IpPortHint");
            }

            if (minimum.HasValue && maximum.HasValue)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    LanguageManager.GetText("TouchKeyboard.Range.Between"),
                    title,
                    FormatDecimal(minimum.Value),
                    FormatDecimal(maximum.Value));
            }

            if (minimum.HasValue)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    LanguageManager.GetText("TouchKeyboard.Range.Minimum"),
                    title,
                    FormatDecimal(minimum.Value));
            }

            if (maximum.HasValue)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    LanguageManager.GetText("TouchKeyboard.Range.Maximum"),
                    title,
                    FormatDecimal(maximum.Value));
            }

            return title;
        }

        /// <summary>用简洁的不变区域格式显示键盘范围数值。</summary>
        private static string FormatDecimal(decimal value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>构建四行数字键盘，并保留明确的清空、取消和确认操作。</summary>
        private Control BuildNumericKeyboard()
        {
            TableLayoutPanel keyboard = CreateKeyboardGrid(4, 4);
            string[,] keyRows =
            {
                { "7", "8", "9", BackspaceKey },
                { "4", "5", "6", ClearKey },
                { "1", "2", "3", ToggleSignKey },
                { "0", ".", CancelKey, ConfirmKey }
            };

            for (int row = 0; row < keyRows.GetLength(0); row++)
            {
                for (int column = 0; column < keyRows.GetLength(1); column++)
                {
                    string keyText = keyRows[row, column];
                    Button button = CreateKeyButton(
                        GetKeyDisplayText(keyText),
                        keyText == ConfirmKey,
                        keyText == CancelKey);
                    if (keyText == ".")
                    {
                        button.Enabled = _allowDecimal;
                    }
                    else if (keyText == ToggleSignKey)
                    {
                        button.Enabled = _allowNegative;
                    }

                    WireNumericButton(button, keyText);
                    keyboard.Controls.Add(button, column, row);
                }
            }

            return keyboard;
        }

        /// <summary>构建仅包含 IPv4、端口和编辑操作的四行触控键盘。</summary>
        private Control BuildIpPortKeyboard()
        {
            TableLayoutPanel keyboard = CreateKeyboardGrid(4, 4);
            string[,] keyRows =
            {
                { "7", "8", "9", BackspaceKey },
                { "4", "5", "6", ClearKey },
                { "1", "2", "3", ":" },
                { "0", ".", CancelKey, ConfirmKey }
            };

            for (int row = 0; row < keyRows.GetLength(0); row++)
            {
                for (int column = 0; column < keyRows.GetLength(1); column++)
                {
                    string key = keyRows[row, column];
                    Button button = CreateKeyButton(
                        GetKeyDisplayText(key),
                        key == ConfirmKey,
                        key == CancelKey);
                    WireIpPortButton(button, key);
                    keyboard.Controls.Add(button, column, row);
                }
            }

            return keyboard;
        }

        /// <summary>构建数字、QWERTY 字母、符号和操作键组成的完整键盘。</summary>
        private Control BuildFullKeyboard()
        {
            TableLayoutPanel keyboard = CreateKeyboardGrid(10, 4);
            AddCharacterRow(keyboard, 0, new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" });
            AddLetterRow(keyboard, 1, new[] { "q", "w", "e", "r", "t", "y", "u", "i", "o", "p" }, 0);

            _shiftButton = CreateKeyButton("Shift", false, false);
            _shiftButton.Click += delegate { ToggleShift(); };
            keyboard.Controls.Add(_shiftButton, 0, 2);
            keyboard.SetColumnSpan(_shiftButton, 2);
            AddLetterRow(keyboard, 2, new[] { "z", "x", "c", "v", "b", "n", "m" }, 2);

            Button backspaceButton = CreateKeyButton("⌫", false, false);
            backspaceButton.Click += delegate { Backspace(); };
            keyboard.Controls.Add(backspaceButton, 9, 2);

            AddCharacterRow(keyboard, 3, new[] { ":", ".", "/", "-", "_" });
            Button clearButton = CreateKeyButton(LanguageManager.GetText("TouchKeyboard.Clear"), false, false);
            clearButton.Click += delegate { ClearDisplay(); };
            keyboard.Controls.Add(clearButton, 5, 3);

            Button cancelButton = CreateKeyButton(LanguageManager.GetText("TouchKeyboard.Cancel"), false, true);
            cancelButton.Click += delegate { CancelInput(); };
            keyboard.Controls.Add(cancelButton, 6, 3);
            keyboard.SetColumnSpan(cancelButton, 2);

            Button confirmButton = CreateKeyButton(LanguageManager.GetText("TouchKeyboard.OK"), true, false);
            confirmButton.Click += delegate { ConfirmInput(); };
            keyboard.Controls.Add(confirmButton, 8, 3);
            keyboard.SetColumnSpan(confirmButton, 2);
            AcceptButton = confirmButton;
            CancelButton = cancelButton;
            return keyboard;
        }

        /// <summary>创建均分列宽和固定触控行高的键盘网格。</summary>
        private static TableLayoutPanel CreateKeyboardGrid(int columns, int rows)
        {
            TableLayoutPanel keyboard = new TableLayoutPanel();
            keyboard.ColumnCount = columns;
            keyboard.RowCount = rows;
            keyboard.Dock = DockStyle.Fill;
            keyboard.BackColor = CanvasColor;
            keyboard.Margin = new Padding(0);

            for (int column = 0; column < columns; column++)
            {
                keyboard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns));
            }

            for (int row = 0; row < rows; row++)
            {
                keyboard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / rows));
            }

            return keyboard;
        }

        /// <summary>创建统一的高对比度触控按键，并区分主操作与取消操作。</summary>
        private static Button CreateKeyButton(string text, bool primary, bool cancel)
        {
            Button button = new Button();
            button.Dock = DockStyle.Fill;
            button.Margin = new Padding(4);
            button.MinimumSize = new Size(72, 56);
            button.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = primary ? PrimaryColor : Color.FromArgb(203, 213, 225);
            button.UseVisualStyleBackColor = false;
            button.Text = text;
            button.ForeColor = primary ? Color.White : TextColor;
            button.BackColor = primary
                ? PrimaryColor
                : cancel ? MutedButtonColor : SurfaceColor;
            return button;
        }

        /// <summary>把一行普通字符键加入完整键盘。</summary>
        private void AddCharacterRow(TableLayoutPanel keyboard, int row, string[] characters)
        {
            for (int column = 0; column < characters.Length; column++)
            {
                string character = characters[column];
                Button button = CreateKeyButton(character, false, false);
                button.Click += delegate { AppendText(character); };
                keyboard.Controls.Add(button, column, row);
            }
        }

        /// <summary>把一行字母键加入完整键盘，并记录按键以便 Shift 更新大小写。</summary>
        private void AddLetterRow(TableLayoutPanel keyboard, int row, string[] letters, int startColumn)
        {
            for (int index = 0; index < letters.Length; index++)
            {
                string letter = letters[index];
                Button button = CreateKeyButton(letter, false, false);
                _letterButtons.Add(button, letter);
                button.Click += delegate { AppendText(_shiftEnabled ? letter.ToUpperInvariant() : letter); };
                keyboard.Controls.Add(button, startColumn + index, row);
            }
        }

        /// <summary>根据数字键含义连接输入、删除、清空、取消和确认行为。</summary>
        private void WireNumericButton(Button button, string keyText)
        {
            if (keyText == BackspaceKey)
            {
                button.Click += delegate { Backspace(); };
            }
            else if (keyText == ClearKey)
            {
                button.Click += delegate { ClearDisplay(); };
            }
            else if (keyText == ToggleSignKey)
            {
                button.Click += delegate { ToggleSign(); };
            }
            else if (keyText == CancelKey)
            {
                button.Click += delegate { CancelInput(); };
                CancelButton = button;
            }
            else if (keyText == ConfirmKey)
            {
                button.Click += delegate { ConfirmInput(); };
                AcceptButton = button;
            }
            else
            {
                button.Click += delegate { AppendNumericText(keyText); };
            }
        }

        /// <summary>连接 IP:Port 键盘的输入、删除、清空、取消和确认行为。</summary>
        private void WireIpPortButton(Button button, string key)
        {
            if (key == BackspaceKey)
            {
                button.Click += delegate { Backspace(); };
            }
            else if (key == ClearKey)
            {
                button.Click += delegate { ClearDisplay(); };
            }
            else if (key == CancelKey)
            {
                button.Click += delegate { CancelInput(); };
                CancelButton = button;
            }
            else if (key == ConfirmKey)
            {
                button.Click += delegate { ConfirmInput(); };
                AcceptButton = button;
            }
            else
            {
                button.Click += delegate { AppendText(key); };
            }
        }

        /// <summary>把内部操作键标识转换为当前语言下的按键标题。</summary>
        private static string GetKeyDisplayText(string key)
        {
            if (key == BackspaceKey)
            {
                return "⌫";
            }

            if (key == ClearKey)
            {
                return LanguageManager.GetText("TouchKeyboard.Clear");
            }

            if (key == ToggleSignKey)
            {
                return "-/+";
            }

            if (key == CancelKey)
            {
                return LanguageManager.GetText("TouchKeyboard.Cancel");
            }

            if (key == ConfirmKey)
            {
                return LanguageManager.GetText("TouchKeyboard.OK");
            }

            return key;
        }

        /// <summary>插入数字或小数点，并阻止输入多个小数点。</summary>
        private void AppendNumericText(string text)
        {
            if (text == "." && (_display.Text.Contains(".") || _display.Text.Contains(",")))
            {
                return;
            }

            if (text != "." && _display.Text == "0" && _display.SelectionLength == 0)
            {
                _display.SelectAll();
            }

            AppendText(text);
        }

        /// <summary>在当前光标或选区位置插入文本，并清除旧的校验提示。</summary>
        private void AppendText(string text)
        {
            int selectionStart = _display.SelectionStart;
            string updatedText = _display.Text.Remove(selectionStart, _display.SelectionLength);
            _display.Text = updatedText.Insert(selectionStart, text);
            _display.SelectionStart = selectionStart + text.Length;
            _display.SelectionLength = 0;
            ClearError();
            _display.Focus();
        }

        /// <summary>删除选区或光标前一个字符。</summary>
        private void Backspace()
        {
            if (_display.SelectionLength > 0)
            {
                int selectionStart = _display.SelectionStart;
                _display.Text = _display.Text.Remove(selectionStart, _display.SelectionLength);
                _display.SelectionStart = selectionStart;
            }
            else if (_display.SelectionStart > 0)
            {
                int removalIndex = _display.SelectionStart - 1;
                _display.Text = _display.Text.Remove(removalIndex, 1);
                _display.SelectionStart = removalIndex;
            }

            ClearError();
            _display.Focus();
        }

        /// <summary>清空当前输入并保留输入焦点。</summary>
        private void ClearDisplay()
        {
            _display.Clear();
            ClearError();
            _display.Focus();
        }

        /// <summary>在允许负数时切换当前数值的正负号。</summary>
        private void ToggleSign()
        {
            if (!_allowNegative)
            {
                return;
            }

            if (_display.Text.StartsWith("-", StringComparison.Ordinal))
            {
                _display.Text = _display.Text.Substring(1);
            }
            else
            {
                _display.Text = "-" + _display.Text;
            }

            _display.SelectionStart = _display.TextLength;
            ClearError();
            _display.Focus();
        }

        /// <summary>切换完整键盘字母大小写，并同步所有字母键标题。</summary>
        private void ToggleShift()
        {
            _shiftEnabled = !_shiftEnabled;
            _shiftButton.Text = _shiftEnabled ? "SHIFT" : "Shift";
            foreach (KeyValuePair<Button, string> entry in _letterButtons)
            {
                entry.Key.Text = _shiftEnabled ? entry.Value.ToUpperInvariant() : entry.Value;
            }
        }

        /// <summary>取消本次输入，不修改调用方控件。</summary>
        private void CancelInput()
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        /// <summary>校验并提交输入；数值无效时留在窗口内显示可操作提示。</summary>
        private void ConfirmInput()
        {
            if (_mode == TouchKeyboardMode.Numeric)
            {
                decimal numericValue;
                if (!TryValidateNumericValue(out numericValue))
                {
                    return;
                }
            }
            else if (_mode == TouchKeyboardMode.IpPort)
            {
                string normalized;
                if (!TryValidateIpPort(_display.Text, out normalized))
                {
                    ShowError(LanguageManager.GetText("TouchKeyboard.Error.InvalidIpPort"));
                    return;
                }

                _display.Text = normalized;
            }

            ResultText = _display.Text;
            DialogResult = DialogResult.OK;
            Close();
        }

        /// <summary>解析数字并检查整数、小数及上下界约束，失败时显示内联提示。</summary>
        private bool TryValidateNumericValue(out decimal value)
        {
            NumberStyles styles = NumberStyles.Number | NumberStyles.AllowLeadingSign;
            if (!decimal.TryParse(_display.Text, styles, CultureInfo.CurrentCulture, out value)
                && !decimal.TryParse(_display.Text, styles, CultureInfo.InvariantCulture, out value))
            {
                ShowError(LanguageManager.GetText("TouchKeyboard.Error.InvalidNumber"));
                return false;
            }

            if (!_allowDecimal && decimal.Truncate(value) != value)
            {
                ShowError(LanguageManager.GetText("TouchKeyboard.Error.IntegerOnly"));
                return false;
            }

            if (_minimum.HasValue && value < _minimum.Value)
            {
                ShowError(string.Format(
                    CultureInfo.InvariantCulture,
                    LanguageManager.GetText("TouchKeyboard.Error.BelowMinimum"),
                    FormatDecimal(_minimum.Value)));
                return false;
            }

            if (_maximum.HasValue && value > _maximum.Value)
            {
                ShowError(string.Format(
                    CultureInfo.InvariantCulture,
                    LanguageManager.GetText("TouchKeyboard.Error.AboveMaximum"),
                    FormatDecimal(_maximum.Value)));
                return false;
            }

            return true;
        }

        /// <summary>显示内联校验错误，并把焦点放回输入框。</summary>
        private void ShowError(string message)
        {
            _errorLabel.Text = message;
            _display.Focus();
            _display.SelectAll();
        }

        /// <summary>清除已经不适用于当前输入的错误提示。</summary>
        private void ClearError()
        {
            _errorLabel.Text = string.Empty;
        }
    }
}
