using System.Drawing.Drawing2D;
using System.Drawing.Text;
using ChessGame.Enums;
using ChessGame.Game;
using ChessGame.Models;
using ChessGame.Pieces;

namespace ChessGame.UI;

public class ChessForm : Form
{
    //  Theme — icy blue board 
    static readonly Color LightSq = Color.FromArgb(210, 224, 234);
    static readonly Color DarkSq = Color.FromArgb(150, 178, 200);
    static readonly Color SelSq = Color.FromArgb(170, 210, 235);
    static readonly Color ValidL = Color.FromArgb(190, 212, 225);
    static readonly Color ValidD = Color.FromArgb(135, 168, 195);
    static readonly Color HoverL = Color.FromArgb(175, 215, 240);
    static readonly Color HoverD = Color.FromArgb(130, 190, 225);
    static readonly Color Bg = Color.FromArgb(49, 46, 43);
    static readonly Color Pnl = Color.FromArgb(39, 37, 34);
    static readonly Color Acc = Color.FromArgb(129, 182, 76);
    static readonly Color Txt = Color.FromArgb(200, 200, 200);
    static readonly Color ArrClr = Color.FromArgb(150, 255, 170, 0);
    static readonly Color ResignClr = Color.FromArgb(180, 60, 60);
    static readonly Color DrawClr = Color.FromArgb(160, 140, 60);
    const int SPW = 375;

    //  Game
    readonly GameManager _game;
    Position? _sel;
    List<Position> _legal = new();
    bool _gameEnded;
    string _endReason = "";

    //  Bot mode
    readonly bool _botMode;
    readonly ChessBot? _bot;
    readonly PieceColor _playerColor;

    //  Options
    bool _optArr, _optTmr;
    int _tmrMin = 10;

    //  Arrows
    Position? _arrS, _arrD;
    readonly List<(Position f, Position t)> _arrows = new();

    //  Drag & drop
    bool _dragging;
    Position? _dragFrom;
    Point _dragPt;

    //  Timer
    double _wTime, _bTime;
    bool _clkRun;
    DateTime _lastTk;
    readonly System.Windows.Forms.Timer _clk;

    //  Controls
    DoubleBufferedPanel _brd = null!;
    Panel _side = null!;
    Button _btnBack = null!;
    Label _lblTurn = null!, _lblStat = null!;
    Label _lblWT = null!, _lblBT = null!;
    Label _lblWC = null!, _lblBC = null!;
    ListBox _lst = null!;
    Button _btnNew = null!, _btnOpt = null!, _btnTmr = null!;
    Button _btnResW = null!, _btnResB = null!, _btnDraw = null!;
    Button _btnRes = null!;
    int _sq = 72;

    //  Same-screen constructor
    public ChessForm() : this(PieceColor.White, 0, false, 10) { }

    //  Bot-mode constructor
    public ChessForm(PieceColor playerColor, int difficulty, bool timerOn, int timerMin)
    {
        _game = new GameManager();
        _game.OnPromotionRequired += PromoDlg;
        _clk = new() { Interval = 100 };
        _clk.Tick += ClkTick;

        _botMode = difficulty > 0;
        _playerColor = playerColor;
        if (_botMode)
        {
            PieceColor botColor = playerColor == PieceColor.White ? PieceColor.Black : PieceColor.White;
            _bot = new ChessBot(botColor, difficulty);
        }

        _optTmr = timerOn;
        _tmrMin = timerMin;
        _wTime = _bTime = _tmrMin * 60;

        BuildUI();

        if (_botMode && _playerColor == PieceColor.Black)
            Shown += (_, _) => BeginInvoke(new Action(DoBotMove));
    }

    //  BUILD UI

    void BuildUI()
    {
        Text = _botMode ? "♔ Chess Game — vs Bot" : "♔ Chess Game — Same Screen";
        BackColor = Bg;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true; MinimizeBox = true;
        MinimumSize = new Size(780, 680); ClientSize = new Size(940, 720);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9);

        _brd = new DoubleBufferedPanel { BackColor = Color.Transparent, Cursor = Cursors.Hand };
        _brd.Paint += PaintBoard;
        _brd.MouseDown += BrdDown;
        _brd.MouseMove += BrdMove;
        _brd.MouseUp += BrdUp;
        Controls.Add(_brd);

        _side = new Panel { BackColor = Pnl }; Controls.Add(_side);
        BuildSide();
        Resize += (_, _) => Layout();
        Layout();
    }

    void Layout()
    {
        int m = 40, aw = ClientSize.Width - SPW - 20, ah = ClientSize.Height - 10;
        int bp = Math.Min(aw - m * 2, ah - m * 2); bp = Math.Max(bp, 200);
        _sq = bp / 8; bp = _sq * 8;
        _brd.Location = new Point(Math.Max((aw - bp) / 2, m), Math.Max((ah - bp) / 2, m));
        _brd.Size = new Size(bp, bp);
        _side.Location = new Point(ClientSize.Width - SPW, 0);
        _side.Size = new Size(SPW, ClientSize.Height);
        LayoutSide(); _brd.Invalidate(); Invalidate();
    }

    void BuildSide()
    {
        int p = 24, y = 8;

        //  Back arrow button at top-left
        _btnBack = new Button
        {
            Text = "Back to Menu",
            Location = new Point(8, y),
            Size = new Size(160, 32),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(55, 53, 50),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _btnBack.FlatAppearance.BorderSize = 0;
        _btnBack.Click += (_, _) => GoBack();
        _side.Controls.Add(_btnBack);


        y += 40;

        _lblBT = TmrLbl(p, y); _side.Controls.Add(_lblBT); y += 48;
        _lblTurn = new Label
        {
            Location = new Point(p, y),
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            BackColor = Color.Transparent
        };
        _side.Controls.Add(_lblTurn); y += 36;
        _lblStat = new Label
        {
            Location = new Point(p, y),
            Size = new Size(SPW - p * 2, 28),
            ForeColor = Acc,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            BackColor = Color.Transparent
        };
        _side.Controls.Add(_lblStat); y += 32;
        _side.Controls.Add(Sep(p, y)); y += 12;
        SLbl("CAPTURED", p, y); y += 20;

        //  Captured pieces — simple labels, original style
        _lblWC = new Label
        {
            Location = new Point(p, y),
            Size = new Size(SPW - p * 2, 30),
            ForeColor = Color.FromArgb(180, 180, 180),
            Font = new Font("Segoe UI Symbol", 14),
            BackColor = Color.Transparent
        };
        _side.Controls.Add(_lblWC); y += 26;
        _lblBC = new Label
        {
            Location = new Point(p, y),
            Size = new Size(SPW - p * 2, 30),
            ForeColor = Color.FromArgb(180, 180, 180),
            Font = new Font("Segoe UI Symbol", 14),
            BackColor = Color.Transparent
        };
        _side.Controls.Add(_lblBC); y += 34;

        _side.Controls.Add(Sep(p, y)); y += 12;
        SLbl("MOVE HISTORY", p, y); y += 20;
        _lst = new ListBox
        {
            Location = new Point(p, y),
            Size = new Size(SPW - p * 2, 200),
            BackColor = Color.FromArgb(32, 30, 28),
            ForeColor = Txt,
            Font = new Font("Cascadia Mono", 10),
            BorderStyle = BorderStyle.None,
            IntegralHeight = false
        };
        _side.Controls.Add(_lst);
        _lblWT = TmrLbl(p, 0); _side.Controls.Add(_lblWT);

        int hw = (SPW - p * 2 - 10) / 2;
        int fw = SPW - p * 2;

        if (_botMode)
        {
            _btnRes = MkBtn("⚐  Resign", fw, ResignClr);
            _btnRes.Click += (_, _) => Resign(_playerColor);
            _side.Controls.Add(_btnRes);
            _btnResW = new Button { Visible = false }; _side.Controls.Add(_btnResW);
            _btnResB = new Button { Visible = false }; _side.Controls.Add(_btnResB);
        }
        else
        {
            //  Flags swapped for better contrast on dark background
            _btnResW = MkBtn("⚑ White Resigns", hw, ResignClr);
            _btnResW.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            _btnResW.Click += (_, _) => Resign(PieceColor.White);
            _side.Controls.Add(_btnResW);
            _btnResB = MkBtn("⚐ Black Resigns", hw, ResignClr);
            _btnResB.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            _btnResB.Click += (_, _) => Resign(PieceColor.Black);
            _side.Controls.Add(_btnResB);
            _btnRes = new Button { Visible = false }; _side.Controls.Add(_btnRes);
        }

        _btnDraw = MkBtn("🤝  Offer Draw", fw, DrawClr);
        _btnDraw.Click += (_, _) => OfferDraw();
        _side.Controls.Add(_btnDraw);

        _btnOpt = MkBtn("⚙ Options", _botMode ? fw : hw, Color.FromArgb(60, 58, 55));
        _btnOpt.Click += (_, _) => OptionsDlg();
        _side.Controls.Add(_btnOpt);

        if (_botMode)
        {
            _btnTmr = new Button { Visible = false }; _side.Controls.Add(_btnTmr);
        }
        else
        {
            _btnTmr = MkBtn("⏱ Timer", hw, Color.FromArgb(60, 58, 55));
            _btnTmr.Click += (_, _) => TimerDlg();
            _side.Controls.Add(_btnTmr);
        }

        _btnNew = MkBtn("⟳  New Game", fw, Acc);
        _btnNew.Click += (_, _) => NewGame();
        _side.Controls.Add(_btnNew);

        TmrVis(); RefSide();
    }

    void LayoutSide()
    {
        int p = 24, hw = (SPW - p * 2 - 10) / 2, fw = SPW - p * 2;
        int y = _side.Height - 55;
        _btnNew.Location = new Point(p, y); _btnNew.Width = fw;
        y -= 44;
        _btnOpt.Location = new Point(p, y); _btnOpt.Width = _botMode ? fw : hw;
        if (!_botMode) { _btnTmr.Location = new Point(p + hw + 10, y); _btnTmr.Width = hw; }
        y -= 44;
        _btnDraw.Location = new Point(p, y); _btnDraw.Width = fw;
        y -= 44;
        if (_botMode) { _btnRes.Location = new Point(p, y); _btnRes.Width = fw; }
        else
        {
            _btnResW.Location = new Point(p, y); _btnResW.Width = hw;
            _btnResB.Location = new Point(p + hw + 10, y); _btnResB.Width = hw;
        }
        _lblWT.Location = new Point(p, y - 60); _lblWT.Width = fw;
        _lst.Size = new Size(fw, Math.Max(_lblWT.Top - _lst.Top - 12, 40));
    }

    //  Back to menu with warning
    void GoBack()
    {
        if (!_gameEnded && _game.MoveHistory.Count > 0)
        {
            using var d = new Form
            {
                Text = "Leave Game?",
                ClientSize = new Size(340, 140),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Color.FromArgb(35, 33, 30),
                MaximizeBox = false,
                MinimizeBox = false
            };
            d.Controls.Add(new Label
            {
                Text = "Game is still in progress!",
                Location = new Point(0, 20),
                Size = new Size(340, 35),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(255, 170, 50),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                BackColor = Color.Transparent
            });
            d.Controls.Add(new Label
            {
                Text = "Are you sure you want to leave?",
                Location = new Point(0, 50),
                Size = new Size(340, 30),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Txt,
                Font = new Font("Segoe UI", 10),
                BackColor = Color.Transparent
            });
            bool confirmed = false;
            var btnNo = new Button
            {
                Text = "Stay",
                Location = new Point(50, 90),
                Size = new Size(110, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Acc,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnNo.FlatAppearance.BorderSize = 0; btnNo.Click += (_, _) => d.Close(); d.Controls.Add(btnNo);
            var btnYes = new Button
            {
                Text = "Leave",
                Location = new Point(180, 90),
                Size = new Size(110, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(180, 60, 60),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnYes.FlatAppearance.BorderSize = 0;
            btnYes.Click += (_, _) => { confirmed = true; d.Close(); };
            d.Controls.Add(btnYes); d.ShowDialog(this);
            if (!confirmed) return;
        }
        _clk.Stop(); _clkRun = false;
        Close();
    }

    //  Timer label — height 42 so digits aren't clipped
    Label TmrLbl(int x, int y) => new()
    {
        Text = FmtT(_tmrMin * 60),
        Location = new Point(x, y),
        Size = new Size(SPW - x * 2, 50),
        ForeColor = Color.White,
        BackColor = Color.FromArgb(28, 26, 24),
        Font = new Font("Cascadia Mono", 18, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleCenter
    };
    Panel Sep(int x, int y) => new()
    {
        Location = new Point(x, y),
        Size = new Size(SPW - x * 2, 1),
        BackColor = Color.FromArgb(70, 68, 65)
    };
    void SLbl(string t, int x, int y) => _side.Controls.Add(new Label
    {
        Text = t,
        Location = new Point(x, y),
        AutoSize = true,
        ForeColor = Color.FromArgb(150, 150, 150),
        Font = new Font("Segoe UI", 8, FontStyle.Bold),
        BackColor = Color.Transparent
    });
    Button MkBtn(string t, int w, Color bg)
    {
        var b = new Button
        {
            Text = t,
            Size = new Size(w, 36),
            FlatStyle = FlatStyle.Flat,
            BackColor = bg,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0; return b;
    }

    //  BOT MOVE

    void DoBotMove()
    {
        if (_gameEnded || _bot == null) return;
        if (_game.CurrentTurn != _bot.Color) return;

        _lblStat.Text = "Bot is thinking...";
        _lblStat.ForeColor = Color.FromArgb(140, 180, 220);
        _brd.Invalidate(); Application.DoEvents();

        var task = Task.Run(() => _bot.GetBestMove(_game));
        task.ContinueWith(t =>
        {
            if (t.Result.HasValue)
                BeginInvoke(new Action(() => { var (f, to) = t.Result.Value; DoMove(f, to); }));
        });
    }

    //  RESIGN & DRAW

    void Resign(PieceColor color)
    {
        if (_gameEnded) return;
        if (_game.MoveHistory.Count == 0) return;
        string who = color.ToString(); string winner = Opp(color).ToString();

        using var d = new Form
        {
            Text = "Resign?",
            ClientSize = new Size(340, 150),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.FromArgb(35, 33, 30),
            MaximizeBox = false,
            MinimizeBox = false
        };
        d.Controls.Add(new Label
        {
            Text = $"Are you sure {who} wants to resign?",
            Location = new Point(0, 25),
            Size = new Size(340, 30),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Txt,
            Font = new Font("Segoe UI", 12),
            BackColor = Color.Transparent
        });
        d.Controls.Add(new Label
        {
            Text = $"{winner} will win the game.",
            Location = new Point(0, 55),
            Size = new Size(340, 25),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(150, 150, 150),
            Font = new Font("Segoe UI", 10),
            BackColor = Color.Transparent
        });
        int bw = 130;
        var btnNo = new Button
        {
            Text = "Cancel",
            Location = new Point(45, 95),
            Size = new Size(bw, 38),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(60, 58, 55),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnNo.FlatAppearance.BorderSize = 0; btnNo.Click += (_, _) => d.Close(); d.Controls.Add(btnNo);
        var btnYes = new Button
        {
            Text = "Resign",
            Location = new Point(45 + bw + 10, 95),
            Size = new Size(bw, 38),
            FlatStyle = FlatStyle.Flat,
            BackColor = ResignClr,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnYes.FlatAppearance.BorderSize = 0;
        btnYes.Click += (_, _) => {
            d.Close(); _clk.Stop(); _clkRun = false; _gameEnded = true; _endReason = "resignation";
            EndDlg("⚐", "RESIGNATION", $"{winner} wins by resignation!", Color.FromArgb(255, 140, 50));
        };
        d.Controls.Add(btnYes); d.ShowDialog(this);
    }

    void OfferDraw()
    {
        if (_gameEnded) return;
        if (_game.MoveHistory.Count == 0) return;

        if (_botMode && _bot != null)
        {
            int eval = _bot.EvaluatePosition(_game);
            if (eval > -200)
            {
                using var d = new Form
                {
                    Text = "Draw Declined",
                    ClientSize = new Size(340, 120),
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    StartPosition = FormStartPosition.CenterParent,
                    BackColor = Color.FromArgb(35, 33, 30),
                    MaximizeBox = false,
                    MinimizeBox = false
                };
                d.Controls.Add(new Label
                {
                    Text = "Bot declines the draw.",
                    Location = new Point(0, 20),
                    Size = new Size(340, 30),
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = Txt,
                    Font = new Font("Segoe UI", 13, FontStyle.Bold),
                    BackColor = Color.Transparent
                });
                
                var btnOk = new Button
                {
                    Text = "OK",
                    Location = new Point(110, 80),
                    Size = new Size(120, 30),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(60, 58, 55),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 10, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnOk.FlatAppearance.BorderSize = 0; btnOk.Click += (_, _) => d.Close(); d.Controls.Add(btnOk);
                d.ShowDialog(this);
            }
            else
            {
                _clk.Stop(); _clkRun = false; _gameEnded = true; _endReason = "agreement";
                EndDlg("🤝", "DRAW", "Bot accepts the draw.", Color.FromArgb(180, 180, 100));
            }
            return;
        }

        string who = _game.CurrentTurn.ToString(); string other = Opp(_game.CurrentTurn).ToString();
        using var dd = new Form
        {
            Text = "Draw Offer",
            ClientSize = new Size(360, 160),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.FromArgb(35, 33, 30),
            MaximizeBox = false,
            MinimizeBox = false
        };
        dd.Controls.Add(new Label
        {
            Text = $"{who} offers a draw.",
            Location = new Point(0, 20),
            Size = new Size(360, 30),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Txt,
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            BackColor = Color.Transparent
        });
        dd.Controls.Add(new Label
        {
            Text = $"Does {other} accept?",
            Location = new Point(0, 52),
            Size = new Size(360, 30),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(170, 170, 170),
            Font = new Font("Segoe UI", 11),
            BackColor = Color.Transparent
        });
        int dbw = 140;
        var btnDec = new Button
        {
            Text = "Decline",
            Location = new Point(40, 100),
            Size = new Size(dbw, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(60, 58, 55),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnDec.FlatAppearance.BorderSize = 0; btnDec.Click += (_, _) => dd.Close(); dd.Controls.Add(btnDec);
        var btnAcc = new Button
        {
            Text = "Accept Draw",
            Location = new Point(40 + dbw + 10, 100),
            Size = new Size(dbw, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = DrawClr,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnAcc.FlatAppearance.BorderSize = 0;
        btnAcc.Click += (_, _) => {
            dd.Close(); _clk.Stop(); _clkRun = false; _gameEnded = true; _endReason = "agreement";
            EndDlg("🤝", "DRAW", "Game drawn by mutual agreement.", Color.FromArgb(180, 180, 100));
        };
        dd.Controls.Add(btnAcc); dd.ShowDialog(this);
    }

    //  PAINT

    void PaintBoard(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        Position? hover = null;
        if (_dragging && _dragFrom.HasValue)
        {
            int hc = Math.Clamp(_dragPt.X / _sq, 0, 7); int hr = Math.Clamp(_dragPt.Y / _sq, 0, 7);
            var hpos = new Position(hr, hc);
            if (hpos != _dragFrom.Value && _legal.Contains(hpos)) hover = hpos;
        }

        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
            {
                var pos = new Position(r, c);
                bool li = (r + c) % 2 == 0;
                int x = c * _sq, y = r * _sq;

                Color bg = li ? LightSq : DarkSq;
                if (_sel.HasValue && pos == _sel.Value) bg = SelSq;
                if (_legal.Contains(pos)) bg = li ? ValidL : ValidD;
                if (hover.HasValue && pos == hover.Value) bg = li ? HoverL : HoverD;
                using (var b = new SolidBrush(bg)) g.FillRectangle(b, x, y, _sq, _sq);

                float fs = Math.Max(_sq * 0.15f, 8f);
                using var cf = new Font("Segoe UI", fs, FontStyle.Bold);
                using var cb = new SolidBrush(Color.FromArgb(140, li ? DarkSq : LightSq));
                if (c == 0) g.DrawString((8 - r).ToString(), cf, cb, x + 3, y + 2);
                if (r == 7)
                {
                    var s = ((char)('a' + c)).ToString(); var m2 = g.MeasureString(s, cf);
                    g.DrawString(s, cf, cb, x + _sq - m2.Width - 2, y + _sq - m2.Height - 1);
                }

                var pc = _game.Board.GetPiece(pos);
                if (_legal.Contains(pos) && pc == null && !(hover.HasValue && pos == hover.Value))
                {
                    int ds = (int)(_sq * 0.26), d = (_sq - ds) / 2;
                    using var db = new SolidBrush(Color.FromArgb(60, 0, 0, 0)); g.FillEllipse(db, x + d, y + d, ds, ds);
                }
                else if (_legal.Contains(pos) && pc != null)
                {
                    float rw = Math.Max(_sq * 0.06f, 3f); int ins = (int)(rw / 2) + 2;
                    using var rp = new Pen(Color.FromArgb(60, 0, 0, 0), rw);
                    g.DrawEllipse(rp, x + ins, y + ins, _sq - ins * 2, _sq - ins * 2);
                }

                bool isDragOrigin = _dragging && _dragFrom.HasValue && _dragFrom.Value == pos;
                if (pc != null && !isDragOrigin) DrawPiece(g, pc, x, y);
            }

        if (_optArr)
        {
            foreach (var (f, t) in _arrows) DrawArrow(g, f, t);
            if (_arrS.HasValue && _arrD.HasValue && _arrS.Value != _arrD.Value)
                DrawArrow(g, _arrS.Value, _arrD.Value);
        }

        if (_dragging && _dragFrom.HasValue)
        {
            var dp = _game.Board.GetPiece(_dragFrom.Value);
            if (dp != null) DrawPiece(g, dp, _dragPt.X - _sq / 2, _dragPt.Y - _sq / 2);
        }
    }

    void DrawPiece(Graphics g, Piece p, int x, int y)
    {
        char sym = p.Color == PieceColor.White
            ? p.Type switch
            {
                PieceType.King => '♔',
                PieceType.Queen => '♕',
                PieceType.Rook => '♖',
                PieceType.Bishop => '♗',
                PieceType.Knight => '♘',
                PieceType.Pawn => '♙',
                _ => '?'
            }
            : p.Type switch
            {
                PieceType.King => '♚',
                PieceType.Queen => '♛',
                PieceType.Rook => '♜',
                PieceType.Bishop => '♝',
                PieceType.Knight => '♞',
                PieceType.Pawn => '♟',
                _ => '?'
            };
        using var ff = new FontFamily("Segoe UI Symbol");
        using var path = new GraphicsPath();
        var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        path.AddString(sym.ToString(), ff, 0, _sq * 0.62f, new RectangleF(x, y - _sq * 0.03f, _sq, _sq), fmt);
        if (p.Color == PieceColor.White)
        {
            using var sp = new Pen(Color.FromArgb(80, 80, 80), _sq * 0.04f) { LineJoin = LineJoin.Round };
            g.DrawPath(sp, path); using var fb = new SolidBrush(Color.FromArgb(250, 245, 235)); g.FillPath(fb, path);
        }
        else
        {
            using var ep = new Pen(Color.FromArgb(100, 180, 180, 180), _sq * 0.035f) { LineJoin = LineJoin.Round };
            g.DrawPath(ep, path); using var fb = new SolidBrush(Color.FromArgb(55, 55, 55)); g.FillPath(fb, path);
        }
    }

    void DrawArrow(Graphics g, Position f, Position t)
    {
        float x1 = f.Col * _sq + _sq / 2f, y1 = f.Row * _sq + _sq / 2f;
        float x2 = t.Col * _sq + _sq / 2f, y2 = t.Row * _sq + _sq / 2f; float w = _sq * 0.12f;
        using var pen = new Pen(ArrClr, w) { StartCap = LineCap.Round };
        pen.CustomEndCap = new AdjustableArrowCap(3f, 4f); g.DrawLine(pen, x1, y1, x2, y2);
    }

    //  MOUSE

    void BrdDown(object? sender, MouseEventArgs e)
    {
        int c = e.X / _sq, r = e.Y / _sq;
        if (c < 0 || c > 7 || r < 0 || r > 7) return;
        var pos = new Position(r, c);
        if (e.Button == MouseButtons.Right) { if (_optArr) { _arrS = pos; _arrD = pos; } return; }
        if (e.Button != MouseButtons.Left) return;
        if (_gameEnded || _game.State is GameState.Checkmate or GameState.Stalemate
            or GameState.DrawByRepetition or GameState.DrawBy50Moves) return;
        if (_botMode && _game.CurrentTurn != _playerColor) return;
        if (_arrows.Count > 0) { _arrows.Clear(); _brd.Invalidate(); }
        var piece = _game.Board.GetPiece(pos);
        if (piece != null && piece.Color == _game.CurrentTurn)
        {
            _sel = pos; _legal = _game.GetLegalMoves(piece);
            _dragging = true; _dragFrom = pos; _dragPt = e.Location; _brd.Invalidate();
        }
    }

    void BrdMove(object? sender, MouseEventArgs e)
    {
        if (_arrS.HasValue && e.Button == MouseButtons.Right && _optArr)
        {
            var nv = new Position(Math.Clamp(e.Y / _sq, 0, 7), Math.Clamp(e.X / _sq, 0, 7));
            if (_arrD == null || _arrD.Value != nv) { _arrD = nv; _brd.Invalidate(); }
            return;
        }
        if (_dragging && e.Button == MouseButtons.Left) { _dragPt = e.Location; _brd.Invalidate(); }
    }

    void BrdUp(object? sender, MouseEventArgs e)
    {
        int c = Math.Clamp(e.X / _sq, 0, 7), r = Math.Clamp(e.Y / _sq, 0, 7);
        var pos = new Position(r, c);
        if (e.Button == MouseButtons.Right)
        {
            if (_optArr && _arrS.HasValue)
            {
                if (_arrS.Value == pos) _arrows.Clear();
                else { var a = (_arrS.Value, pos); if (_arrows.Contains(a)) _arrows.Remove(a); else _arrows.Add(a); }
                _arrS = null; _arrD = null; _brd.Invalidate();
            }
            return;
        }
        if (e.Button != MouseButtons.Left) return;

        if (_dragging && _dragFrom.HasValue)
        {
            _dragging = false; var from = _dragFrom.Value; _dragFrom = null;
            if (from != pos && _legal.Contains(pos)) { DoMove(from, pos); return; }
            var piece = _game.Board.GetPiece(from);
            if (piece != null && piece.Color == _game.CurrentTurn) { _sel = from; _legal = _game.GetLegalMoves(piece); }
            _brd.Invalidate(); return;
        }

        if (_sel.HasValue)
        {
            if (pos == _sel.Value) { ClearSel(); return; }
            var tgtPc = _game.Board.GetPiece(pos);
            if (tgtPc != null && tgtPc.Color == _game.CurrentTurn) { _sel = pos; _legal = _game.GetLegalMoves(tgtPc); _brd.Invalidate(); return; }
            if (_legal.Contains(pos)) { DoMove(_sel.Value, pos); return; }
            ClearSel();
        }
    }

    void ClearSel() { _sel = null; _legal.Clear(); _brd.Invalidate(); }

    //  MOVE EXECUTION

    void DoMove(Position from, Position to)
    {
        _game.TryMove(from, to); _sel = null; _legal.Clear();
        if (_optTmr && !_clkRun && _game.MoveHistory.Count >= 1)
        { _clkRun = true; _lastTk = DateTime.UtcNow; _clk.Start(); }
        _brd.Invalidate(); RefSide();
        if (_game.State is GameState.Checkmate or GameState.Stalemate
            or GameState.DrawByRepetition or GameState.DrawBy50Moves)
        { _clk.Stop(); _clkRun = false; _gameEnded = true; GameOverDlg(); return; }
        if (_botMode && _game.CurrentTurn != _playerColor && !_gameEnded)
            BeginInvoke(new Action(DoBotMove));
    }

    //  TIMER

    void ClkTick(object? sender, EventArgs e)
    {
        if (!_clkRun) return;
        double dt = (DateTime.UtcNow - _lastTk).TotalSeconds; _lastTk = DateTime.UtcNow;
        if (_game.CurrentTurn == PieceColor.White) _wTime -= dt; else _bTime -= dt;
        _wTime = Math.Max(0, _wTime); _bTime = Math.Max(0, _bTime); RefTmr();
        if (_wTime <= 0 || _bTime <= 0)
        {
            _clk.Stop(); _clkRun = false; _gameEnded = true;
            EndDlg("⏰", "TIME'S UP!", $"{(_wTime <= 0 ? "Black" : "White")} wins on time!", Color.FromArgb(255, 80, 80));
        }
    }

    void RefTmr()
    {
        _lblWT.Text = FmtT(_wTime); _lblBT.Text = FmtT(_bTime);
        _lblWT.BackColor = _game.CurrentTurn == PieceColor.White && _clkRun ? Color.FromArgb(55, 53, 48) : Color.FromArgb(28, 26, 24);
        _lblBT.BackColor = _game.CurrentTurn == PieceColor.Black && _clkRun ? Color.FromArgb(55, 53, 48) : Color.FromArgb(28, 26, 24);
        _lblWT.ForeColor = _wTime < 30 ? Color.FromArgb(255, 80, 80) : Color.White;
        _lblBT.ForeColor = _bTime < 30 ? Color.FromArgb(255, 80, 80) : Color.White;
    }

    static string FmtT(double s)
    {
        if (s <= 0) return "0:00"; int m = (int)(s / 60), sc = (int)(s % 60);
        return s < 60 ? $"{sc}.{(int)((s % 1) * 10)}" : $"{m}:{sc:D2}";
    }
    void TmrVis() { _lblWT.Visible = _optTmr; _lblBT.Visible = _optTmr; }

    //  SIDE PANEL

    void RefSide()
    {
        var cur = _game.CurrentTurn;
        if (_botMode) _lblTurn.Text = cur == _playerColor
        ? $"{(_playerColor == PieceColor.White ? "●" : "○")}  Your Turn"
        : $"{(_playerColor == PieceColor.White ? "○" : "●")}  Bot's Turn";
        else _lblTurn.Text = $"{(cur == PieceColor.White ? "●" : "○")}  {cur}'s Turn";

        if (!(_gameEnded && _endReason.Length > 0))
        {
            _lblStat.Text = _game.State switch
            {
                GameState.Check => "⚠  CHECK!",
                GameState.Checkmate => "✓  CHECKMATE!",
                GameState.Stalemate => "🤝 STALEMATE",
                GameState.DrawByRepetition => "🤝  DRAW — Threefold Repetition",
                GameState.DrawBy50Moves => "🤝  DRAW — 50-Move Rule",
                _ => ""
            };
            _lblStat.ForeColor = _game.State switch
            {
                GameState.Check => Color.FromArgb(255, 170, 50),
                GameState.Checkmate => Color.FromArgb(255, 80, 80),
                GameState.Stalemate or GameState.DrawByRepetition or GameState.DrawBy50Moves
                    => Color.FromArgb(150, 150, 150),
                _ => Acc
            };
        }

        _lblWC.Text = string.Join(" ", _game.CapturedPieces.Where(p => p.Color == PieceColor.White)
            .OrderByDescending(p => PV(p.Type)).Select(p => p.Symbol));
        _lblBC.Text = string.Join(" ", _game.CapturedPieces.Where(p => p.Color == PieceColor.Black)
            .OrderByDescending(p => PV(p.Type)).Select(p => p.Symbol));
        _lst.Items.Clear();
        for (int i = 0; i < _game.MoveHistory.Count; i += 2)
        {
            int n = i / 2 + 1; string w = _game.MoveHistory[i].ToString();
            _lst.Items.Add(i + 1 < _game.MoveHistory.Count ? $"  {n,3}.  {w,-10} {_game.MoveHistory[i + 1]}" : $"  {n,3}.  {w}");
        }
        if (_lst.Items.Count > 0) _lst.TopIndex = _lst.Items.Count - 1;
        if (_optTmr) RefTmr();
    }

    //  DIALOGS

    void GameOverDlg()
    {
        bool mate = _game.State == GameState.Checkmate;
        bool drawRep = _game.State == GameState.DrawByRepetition;
        bool draw50 = _game.State == GameState.DrawBy50Moves;

        if (mate)
        {
            string winner = Opp(_game.CurrentTurn).ToString();
            string msg;
            if (_botMode) msg = _game.CurrentTurn == _playerColor ? "Bot wins!" : "You win!";
            else msg = $"{winner} wins!";
            EndDlg("♔", "CHECKMATE", msg, Color.FromArgb(255, 215, 0));
        }
        else if (drawRep)
            EndDlg("🤝", "DRAW", "Threefold repetition — same position 3 times.", Color.FromArgb(150, 150, 150));
        else if (draw50)
            EndDlg("🤝", "DRAW", "50-move rule — no pawn moves or captures.", Color.FromArgb(150, 150, 150));
        else
            EndDlg("🤝", "STALEMATE", "The game is a draw.", Color.FromArgb(150, 150, 150));
    }

    void EndDlg(string icon, string title, string msg, Color color)
    {
        using var d = new Form
        {
            Text = title,
            ClientSize = new Size(360, 270),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.FromArgb(35, 33, 30),
            MaximizeBox = false,
            MinimizeBox = false
        };
        d.Controls.Add(new Label
        {
            Text = icon,
            Location = new Point(0, 18),
            Size = new Size(360, 55),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = color,
            Font = new Font("Segoe UI Symbol", 28),
            BackColor = Color.Transparent
        });
        d.Controls.Add(new Label
        {
            Text = title,
            Location = new Point(0, 75),
            Size = new Size(360, 45),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = color,
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            BackColor = Color.Transparent
        });
        d.Controls.Add(new Label
        {
            Text = msg,
            Location = new Point(0, 122),
            Size = new Size(360, 30),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Txt,
            Font = new Font("Segoe UI", 13),
            BackColor = Color.Transparent
        });
        var btn = new Button
        {
            Text = "New Game",
            Location = new Point(110, 175),
            Size = new Size(140, 44),
            FlatStyle = FlatStyle.Flat,
            BackColor = Acc,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Click += (_, _) => { d.Close(); NewGame(); };
        d.Controls.Add(btn); d.ShowDialog(this);
    }

    void OptionsDlg()
    {
        using var d = new Form
        {
            Text = "⚙ Options",
            ClientSize = new Size(420, 200),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.FromArgb(35, 33, 30),
            MaximizeBox = false,
            MinimizeBox = false
        };
        int y = 25, p = 30;
        d.Controls.Add(new Label
        {
            Text = "Options",
            Location = new Point(p, y),
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            BackColor = Color.Transparent
        }); y += 50;
        var chkArr = new CheckBox
        {
            Text = "  Enable right-click arrows",
            Checked = _optArr,
            Location = new Point(p, y),
            AutoSize = true,
            ForeColor = Txt,
            Font = new Font("Segoe UI", 11),
            BackColor = Color.Transparent
        }; d.Controls.Add(chkArr); y += 26;
        d.Controls.Add(new Label
        {
            Text = "Right-click and drag to draw analysis arrows on the board.",
            Location = new Point(p + 26, y),
            Size = new Size(360, 20),
            ForeColor = Color.FromArgb(120, 120, 120),
            Font = new Font("Segoe UI", 9),
            BackColor = Color.Transparent
        }); y += 38;
        var btnSave = new Button
        {
            Text = "Apply",
            Location = new Point(p, y),
            Size = new Size(360, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = Acc,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += (_, _) => { _optArr = chkArr.Checked; if (!_optArr) _arrows.Clear(); _brd.Invalidate(); d.Close(); };
        d.Controls.Add(btnSave); d.ShowDialog(this);
    }

    void TimerDlg()
    {
        using var d = new Form
        {
            Text = "⏱ Timer",
            ClientSize = new Size(460, 265),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.FromArgb(35, 33, 30),
            MaximizeBox = false,
            MinimizeBox = false
        };
        int y = 25, p = 30;
        d.Controls.Add(new Label
        {
            Text = "Chess Clock",
            Location = new Point(p, y),
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            BackColor = Color.Transparent
        }); y += 50;
        var chkTmr = new CheckBox
        {
            Text = "  Enable chess clock",
            Checked = _optTmr,
            Location = new Point(p, y),
            AutoSize = true,
            ForeColor = Txt,
            Font = new Font("Segoe UI", 11),
            BackColor = Color.Transparent
        }; d.Controls.Add(chkTmr); y += 40;
        d.Controls.Add(new Label
        {
            Text = "Time per player:",
            Location = new Point(p, y + 2),
            AutoSize = true,
            ForeColor = Txt,
            Font = new Font("Segoe UI", 10),
            BackColor = Color.Transparent
        });
        var cmb = new ComboBox
        {
            Location = new Point(p + 155, y - 1),
            Size = new Size(130, 30),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(50, 48, 45),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10)
        };
        cmb.Items.AddRange(new object[] { "1 min", "3 min", "5 min", "10 min", "15 min", "30 min" });
        cmb.SelectedIndex = _tmrMin switch { 1 => 0, 3 => 1, 5 => 2, 10 => 3, 15 => 4, 30 => 5, _ => 3 };
        d.Controls.Add(cmb); y += 55;
        int bw = (400 - 10) / 2;
        var btnApply = new Button
        {
            Text = "Apply to Current",
            Location = new Point(p, y),
            Size = new Size(bw, 42),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(70, 68, 62),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnApply.FlatAppearance.BorderSize = 0;
        btnApply.Click += (_, _) => {
            _optTmr = chkTmr.Checked; _tmrMin = CmbMin(cmb);
            if (_optTmr && !_clkRun) { _wTime = _tmrMin * 60; _bTime = _tmrMin * 60; }
            TmrVis(); RefTmr(); Layout(); d.Close();
        }; d.Controls.Add(btnApply);
        var btnNew = new Button
        {
            Text = "Save & New Game",
            Location = new Point(p + bw + 10, y),
            Size = new Size(bw, 42),
            FlatStyle = FlatStyle.Flat,
            BackColor = Acc,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnNew.FlatAppearance.BorderSize = 0;
        btnNew.Click += (_, _) => { _optTmr = chkTmr.Checked; _tmrMin = CmbMin(cmb); d.Close(); NewGame(); };
        d.Controls.Add(btnNew); d.ShowDialog(this);
    }

    static int CmbMin(ComboBox c) => c.SelectedIndex switch { 0 => 1, 1 => 3, 2 => 5, 3 => 10, 4 => 15, 5 => 30, _ => 10 };

    PieceType PromoDlg()
    {
        using var d = new Form
        {
            Text = "Pawn Promotion",
            ClientSize = new Size(390, 110),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Pnl,
            MaximizeBox = false,
            MinimizeBox = false
        };
        PieceType res = PieceType.Queen;
        d.Controls.Add(new Label
        {
            Text = "Choose promotion piece:",
            Location = new Point(20, 12),
            AutoSize = true,
            ForeColor = Txt,
            Font = new Font("Segoe UI", 10)
        });
        var ch = new[] { ("♛ Queen", PieceType.Queen), ("♜ Rook", PieceType.Rook),
            ("♝ Bishop", PieceType.Bishop), ("♞ Knight", PieceType.Knight) };
        for (int i = 0; i < 4; i++)
        {
            var (t, tp) = ch[i]; var b = new Button
            {
                Text = t,
                Location = new Point(20 + i * 90, 52),
                Size = new Size(82, 42),
                FlatStyle = FlatStyle.Flat,
                BackColor = tp == PieceType.Queen ? Acc : Color.FromArgb(60, 58, 55),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Symbol", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0; b.Click += (_, _) => { res = tp; d.Close(); }; d.Controls.Add(b);
        }
        d.ShowDialog(this); return res;
    }

    void NewGame()
    {
        _clk.Stop(); _clkRun = false;
        _sel = null; _legal.Clear(); _arrows.Clear();
        _dragging = false; _dragFrom = null;
        _gameEnded = false; _endReason = "";
        _game.NewGame(); _lst.Items.Clear();
        _wTime = _tmrMin * 60; _bTime = _tmrMin * 60;
        TmrVis(); RefTmr(); _brd.Invalidate(); RefSide();
        if (_botMode && _playerColor == PieceColor.Black)
            BeginInvoke(new Action(DoBotMove));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); using var pen = new Pen(Color.FromArgb(80, 80, 75), 2);
        e.Graphics.DrawRectangle(pen, _brd.Left - 2, _brd.Top - 2, _brd.Width + 4, _brd.Height + 4);
    }

    static PieceColor Opp(PieceColor c) => c == PieceColor.White ? PieceColor.Black : PieceColor.White;
    static int PV(PieceType t) => t switch
    {
        PieceType.Queen => 9,
        PieceType.Rook => 5,
        PieceType.Bishop => 3,
        PieceType.Knight => 3,
        PieceType.Pawn => 1,
        _ => 0
    };
}

public class DoubleBufferedPanel : Panel
{
    public DoubleBufferedPanel()
    { DoubleBuffered = true; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); }
}