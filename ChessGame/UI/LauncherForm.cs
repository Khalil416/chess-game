using ChessGame.Enums;
using System.Drawing.Drawing2D;

namespace ChessGame.UI;

// Main menu launcher shown when the application starts.
// Offers game mode selection before opening the board.
public class LauncherForm : Form
{
    private readonly Label _iconLbl, _titleLbl;
    private readonly Panel _sep;
    private readonly Button _btnLocal, _btnAI;

    public LauncherForm()
    {
        Text = "♔ Chess Game";
        ClientSize = new Size(480, 340);
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(400, 300);
        MaximizeBox = true;
        BackColor = Color.FromArgb(35, 33, 30);

        _iconLbl = new Label
        {
            Text = "♔",
            Size = new Size(ClientSize.Width, 100),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(210, 224, 234),
            Font = new Font("Segoe UI Symbol", 40),
            BackColor = Color.Transparent
        };
        Controls.Add(_iconLbl);

        _titleLbl = new Label
        {
            Text = "Chess Game",
            Size = new Size(ClientSize.Width, 70),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 24, FontStyle.Bold),
            BackColor = Color.Transparent
        };
        Controls.Add(_titleLbl);

        _sep = new Panel
        {
            Size = new Size(320, 1),
            BackColor = Color.FromArgb(70, 68, 65)
        };
        Controls.Add(_sep);

        int bw = 300, bh = 50;
        _btnLocal = new Button
        {
            Text = " Same Screen",
            Size = new Size(bw, bh),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(129, 182, 76),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _btnLocal.FlatAppearance.BorderSize = 0;
        _btnLocal.Click += (_, _) =>
        {
            Hide();
            var chess = new ChessForm();
            chess.FormClosed += (_, _) => Show();
            chess.Show();
        };
        Controls.Add(_btnLocal);

        _btnAI = new Button
        {
            Text = " Against Bot",
            Size = new Size(bw, bh),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(70, 130, 180),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _btnAI.FlatAppearance.BorderSize = 0;
        _btnAI.Click += (_, _) => ShowBotSetup();
        Controls.Add(_btnAI);

        Resize += (_, _) => CenterAll();
        CenterAll();
    }

    private void CenterAll()
    {
        int cx = ClientSize.Width / 2;
        int totalH = 100 + 70 + 1 + 25 + 50 + 15 + 50;
        int y = Math.Max((ClientSize.Height - totalH) / 2, 10);

        _iconLbl.Location = new Point(0, y);
        _iconLbl.Width = ClientSize.Width;
        y += 100;

        _titleLbl.Location = new Point(0, y);
        _titleLbl.Width = ClientSize.Width;
        y += 70;

        _sep.Location = new Point(cx - 160, y);
        y += 26;

        _btnLocal.Location = new Point(cx - 150, y);
        y += 65;

        _btnAI.Location = new Point(cx - 150, y);
    }

    private void ShowBotSetup()
    {
        using var d = new Form
        {
            Text = "🤖 Bot Setup",
            ClientSize = new Size(400, 380),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.FromArgb(35, 33, 30),
            MaximizeBox = false,
            MinimizeBox = false
        };

        int p = 30, y = 20;

        d.Controls.Add(new Label
        {
            Text = "Bot Setup",
            Location = new Point(p, y),
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            BackColor = Color.Transparent
        });
        y += 50;

        d.Controls.Add(new Label
        {
            Text = "Play as:",
            Location = new Point(p, y + 2),
            AutoSize = true,
            ForeColor = Color.FromArgb(200, 200, 200),
            Font = new Font("Segoe UI", 10),
            BackColor = Color.Transparent
        });
        var cmbColor = new ComboBox
        {
            Location = new Point(p + 140, y - 1),
            Size = new Size(190, 30),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(50, 48, 45),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10)
        };
        cmbColor.Items.AddRange(new object[] { "♔ White", "♚ Black", "🎲 Random" });
        cmbColor.SelectedIndex = 0;
        d.Controls.Add(cmbColor);
        y += 40;

        d.Controls.Add(new Label
        {
            Text = "Difficulty:",
            Location = new Point(p, y + 2),
            AutoSize = true,
            ForeColor = Color.FromArgb(200, 200, 200),
            Font = new Font("Segoe UI", 10),
            BackColor = Color.Transparent
        });
        var cmbDiff = new ComboBox
        {
            Location = new Point(p + 140, y - 1),
            Size = new Size(190, 30),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(50, 48, 45),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10)
        };
        cmbDiff.Items.AddRange(new object[] { "Easy", "Medium", "Hard" });
        cmbDiff.SelectedIndex = 1;
        d.Controls.Add(cmbDiff);
        y += 45;

        var chkTimer = new CheckBox
        {
            Text = "  Enable chess clock",
            Checked = false,
            Location = new Point(p, y),
            AutoSize = true,
            ForeColor = Color.FromArgb(200, 200, 200),
            Font = new Font("Segoe UI", 11),
            BackColor = Color.Transparent
        };
        d.Controls.Add(chkTimer);
        y += 35;

        d.Controls.Add(new Label
        {
            Text = "Time per player:",
            Location = new Point(p + 10, y + 2),
            AutoSize = true,
            ForeColor = Color.FromArgb(150, 150, 150),
            Font = new Font("Segoe UI", 10),
            BackColor = Color.Transparent
        });
        var cmbTime = new ComboBox
        {
            Location = new Point(p + 170, y - 1),
            Size = new Size(160, 30),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(50, 48, 45),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10),
            Enabled = false
        };
        cmbTime.Items.AddRange(new object[] { "1 min", "3 min", "5 min", "10 min", "15 min", "30 min" });
        cmbTime.SelectedIndex = 3;
        d.Controls.Add(cmbTime);

        chkTimer.CheckedChanged += (_, _) => cmbTime.Enabled = chkTimer.Checked;
        y += 55;

        var btnPlay = new Button
        {
            Text = "▶  Start Game",
            Location = new Point(p, y),
            Size = new Size(340, 48),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(129, 182, 76),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnPlay.FlatAppearance.BorderSize = 0;
        btnPlay.Click += (_, _) =>
        {
            int colorIdx = cmbColor.SelectedIndex;
            PieceColor playerColor;
            if (colorIdx == 2)
                playerColor = new Random().Next(2) == 0 ? PieceColor.White : PieceColor.Black;
            else
                playerColor = colorIdx == 0 ? PieceColor.White : PieceColor.Black;

            int difficulty = cmbDiff.SelectedIndex + 1;
            bool timerOn = chkTimer.Checked;
            int timerMin = cmbTime.SelectedIndex switch
            { 0 => 1, 1 => 3, 2 => 5, 3 => 10, 4 => 15, 5 => 30, _ => 10 };

            d.Close();
            Hide();
            var chess = new ChessForm(playerColor, difficulty, timerOn, timerMin);
            chess.FormClosed += (_, _) => Show();
            chess.Show();
        };
        d.Controls.Add(btnPlay);

        d.ShowDialog(this);
    }
}