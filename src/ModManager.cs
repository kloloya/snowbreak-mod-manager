using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("尘白 mod 管理器")]
[assembly: AssemblyProduct("尘白 mod 管理器")]
[assembly: AssemblyDescription("尘白禁区 S1 私服 mod 管理工具")]
[assembly: AssemblyCompany("kloloya")]
[assembly: AssemblyCopyright("© 2026 kloloya")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

static class T
{
    public static readonly Color Bg        = Color.FromArgb(246, 246, 249);
    public static readonly Color TitleBg   = Color.FromArgb(236, 237, 242);
    public static readonly Color Panel     = Color.FromArgb(255, 255, 255);
    public static readonly Color Panel2    = Color.FromArgb(244, 245, 249);
    public static readonly Color Line      = Color.FromArgb(222, 224, 232);
    public static readonly Color Text      = Color.FromArgb(26, 26, 30);
    public static readonly Color Muted     = Color.FromArgb(110, 112, 122);
    public static readonly Color Accent    = Color.FromArgb(226, 59, 59);
    public static readonly Color AccentHot = Color.FromArgb(255, 77, 77);
    public static readonly Color AccentDim = Color.FromArgb(176, 32, 40);
    public static readonly Color Sel       = Color.FromArgb(255, 228, 232);
    static System.Drawing.Text.PrivateFontCollection _pfc;

    public static Font Load(float size, FontStyle style)
    {
        try
        {
            if (_pfc == null)
            {
                _pfc = new System.Drawing.Text.PrivateFontCollection();
                var exeDir = Path.GetDirectoryName(Application.ExecutablePath);
                var dirs = new[] { @"D:\尘白mod\_管理器", exeDir, @"D:\Documents\deepseek-harness\default-workspace\tools" };
                var prefer = new[] { "文鼎PL简报宋_regular.ttf", "鸿雷板书简体_regular.ttf" };
                foreach (var d in dirs)
                {
                    if (!Directory.Exists(d)) continue;
                    foreach (var pn in prefer)
                    {
                        var pp = Path.Combine(d, pn);
                        if (File.Exists(pp)) { _pfc.AddFontFile(pp); break; }
                    }
                    if (_pfc.Families.Length > 0) break;
                }
                if (_pfc.Families.Length == 0)
                    foreach (var d in dirs)
                    {
                        if (!Directory.Exists(d)) continue;
                        foreach (var f in Directory.GetFiles(d, "*.ttf")) { _pfc.AddFontFile(f); break; }
                        if (_pfc.Families.Length > 0) break;
                    }
            }
            if (_pfc.Families.Length > 0)
                return new Font(_pfc.Families[0], size, style);
        }
        catch { }
        return new Font("Microsoft YaHei UI", size, style);
    }

    public static Font F9  = Load(10.5F, FontStyle.Regular);
    public static Font F10 = Load(11F, FontStyle.Regular);
    public static Font F13 = Load(15F, FontStyle.Bold);
}

class RoundButton : Button
{
    public bool Accent = false;
    bool hover, down;
    public RoundButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Color.Transparent;
        ForeColor = T.Text;
        Font = T.F10;
        Cursor = Cursors.Hand;
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Color fill = Accent ? (down ? T.AccentDim : (hover ? T.AccentHot : T.Accent))
                            : (down ? Color.FromArgb(252, 232, 234) : (hover ? Color.FromArgb(255, 240, 242) : T.Panel));
        using (var b = new SolidBrush(fill)) g.FillRectangle(b, r);
        using (var pen = new Pen(Accent ? T.AccentHot : Color.FromArgb(206, 74, 82))) g.DrawRectangle(pen, r);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height),
            Accent ? Color.White : (hover ? T.Accent : T.Text),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
    public static GraphicsPath Round(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        int d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

class CharItem
{
    public string Folder;
    public string Display;
    public override string ToString() { return Display; }
}

class SetItem
{
    public string Folder;
    public string Display;
    public override string ToString() { return Display; }
}

class DarkMenuTable : ProfessionalColorTable
{
    public override Color MenuItemSelected { get { return Color.FromArgb(46, 20, 22); } }
    public override Color MenuItemBorder { get { return T.Accent; } }
    public override Color MenuBorder { get { return T.Line; } }
    public override Color ToolStripDropDownBackground { get { return T.Panel; } }
    public override Color ImageMarginGradientBegin { get { return T.Panel; } }
    public override Color ImageMarginGradientMiddle { get { return T.Panel; } }
    public override Color ImageMarginGradientEnd { get { return T.Panel; } }
}

static class PakIndex
{
    class Entry { public long Size; public DateTime Write; public string[] Assets; }
    static readonly Dictionary<string, Entry> cache = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

    static string ReadFString(byte[] b, ref int p)
    {
        int n = BitConverter.ToInt32(b, p); p += 4;
        if (n < 0)
        {
            n = -n;
            var s = System.Text.Encoding.Unicode.GetString(b, p, n * 2);
            p += n * 2;
            return s.TrimEnd('\0');
        }
        else
        {
            var s = System.Text.Encoding.ASCII.GetString(b, p, n);
            p += n;
            return s.TrimEnd('\0');
        }
    }

    public static string[] Assets(string path)
    {
        var fi = new FileInfo(path);
        Entry e;
        if (cache.TryGetValue(path, out e) && e.Size == fi.Length && e.Write == fi.LastWriteTimeUtc)
            return e.Assets;

        var list = new List<string>();
        try
        {
            var b = File.ReadAllBytes(path);
            int off = -1;
            int limit = Math.Max(0, b.Length - 200);
            for (int o = b.Length - 44; o >= limit; o--)
            {
                if (BitConverter.ToUInt32(b, o) == 0x5A6F12E1u) { off = o; break; }
            }
            if (off >= 0)
            {
                int idxOff = (int)BitConverter.ToInt64(b, off + 8);
                int p = idxOff;
                ReadFString(b, ref p);              // mount point
                int count = BitConverter.ToInt32(b, p); p += 4;
                for (int i = 0; i < count; i++)
                {
                    var name = ReadFString(b, ref p);
                    p += 28;                        // offset, size, usize, compression
                    p += 20;                        // hash
                    int blocks = BitConverter.ToInt32(b, p); p += 4;
                    p += 16 * blocks;
                    p += 1;                         // flags
                    p += 4;                         // block size
                    var norm = System.Text.RegularExpressions.Regex.Replace(name,
                        @"\.(uasset|uexp|ubulk|psk)$", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    list.Add(norm);
                }
            }
        }
        catch { }

        cache[path] = new Entry { Size = fi.Length, Write = fi.LastWriteTimeUtc, Assets = list.ToArray() };
        return cache[path].Assets;
    }
}

static class BgLayer
{
    public static Bitmap Full;

    public static void Render(Form f, Image img)
    {
        Full = new Bitmap(f.ClientSize.Width, f.ClientSize.Height);
        using (var g = Graphics.FromImage(Full))
        {
            g.Clear(T.Bg);
            if (img != null)
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                float scale = Math.Min((float)f.ClientSize.Width / img.Width, (float)f.ClientSize.Height / img.Height);
                int w = (int)(img.Width * scale), h = (int)(img.Height * scale);
                g.DrawImage(img, new Rectangle((f.ClientSize.Width - w) / 2, (f.ClientSize.Height - h) / 2, w, h));
                using (var sh = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
                    g.FillRectangle(sh, 0, 0, f.ClientSize.Width, f.ClientSize.Height);
            }
        }
    }

    public static void PaintAt(Control c, Graphics g)
    {
        if (Full == null) return;
        g.DrawImageUnscaled(Full, -c.Left, -c.Top);
    }
}

class SeeThroughList : ListBox
{
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x14 && BgLayer.Full != null)
        {
            using (var g = Graphics.FromHdc(m.WParam)) BgLayer.PaintAt(this, g);
            m.Result = (IntPtr)1;
            return;
        }
        base.WndProc(ref m);
    }
}

class SeeThroughCheckedList : CheckedListBox
{
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x14 && BgLayer.Full != null)
        {
            using (var g = Graphics.FromHdc(m.WParam)) BgLayer.PaintAt(this, g);
            m.Result = (IntPtr)1;
            return;
        }
        base.WndProc(ref m);
    }
}

class ModManager : Form
{
    static readonly Dictionary<string, string> CharCn = LoadCharMap();

    static string CharMapPath()
    {
        var candidates = new[]
        {
            @"D:\尘白mod\角色名对照.txt",
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "角色名对照.txt")
        };
        foreach (var c in candidates) if (File.Exists(c)) return c;
        return candidates[0];
    }

    static Dictionary<string, string> LoadCharMap()
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Acacia", "阿卡希雅" }, { "Agave", "龙舌兰" }, { "Bubu", "卜卜" },
            { "Chenxing", "辰星" }, { "Cherno", "切尔诺" }, { "Clarina", "克拉琳" },
            { "Eatchel", "伊切尔" }, { "Enya", "恩雅" }, { "Fenny", "芬妮" },
            { "Fritia", "芙提雅" }, { "Haru", "哈露" }, { "Katya", "卡蒂亚" },
            { "Longyan", "胧嫣" }, { "Lyfe", "里芙" }, { "Marian", "茉莉安" },
            { "Mauxir", "猫汐尔" }, { "Mia", "米娅" }, { "Nerida", "娜莉达" },
            { "Nita", "妮塔" }, { "Siris", "瑟瑞斯" }, { "Tess", "泰丝" },
            { "Vidya", "维迪亚" }, { "Yao", "肴" }, { "Base", "基础/通用" },
            { "Boss enemy", "BOSS 敌人" }, { "Mods", "杂项" }
        };
        try
        {
            var path = CharMapPath();
            if (!File.Exists(path)) return d;
            foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
            {
                var t = line.Trim();
                if (t.Length == 0 || t.StartsWith("#") || t.StartsWith(";")) continue;
                var i = t.IndexOf('=');
                if (i <= 0) continue;
                var k = t.Substring(0, i).Trim();
                var v = t.Substring(i + 1).Trim();
                if (k.Length > 0 && v.Length > 0) d[k] = v;
            }
        }
        catch { }
        return d;
    }

    static readonly KeyValuePair<string, string>[] Tags = new[]
    {
        new KeyValuePair<string,string>("a little more naughty", "更露"),
        new KeyValuePair<string,string>("more naughty", "更露"),
        new KeyValuePair<string,string>("a little naughty", "微露"),
        new KeyValuePair<string,string>("semi nude", "半裸"),
        new KeyValuePair<string,string>("semi-nude", "半裸"),
        new KeyValuePair<string,string>("naughty", "露"),
        new KeyValuePair<string,string>("nude", "全裸"),
        new KeyValuePair<string,string>("bunny", "兔女郎"),
        new KeyValuePair<string,string>("bikini", "比基尼"),
        new KeyValuePair<string,string>("swimsuit", "泳装"),
        new KeyValuePair<string,string>("maid", "女仆"),
        new KeyValuePair<string,string>("nurse", "护士"),
        new KeyValuePair<string,string>("wedding", "婚纱"),
        new KeyValuePair<string,string>("lingerie", "内衣"),
        new KeyValuePair<string,string>("default", "默认款"),
        new KeyValuePair<string,string>("cos2", "时装2"),
        new KeyValuePair<string,string>("cos3", "时装3"),
        new KeyValuePair<string,string>("cos4", "时装4"),
        new KeyValuePair<string,string>("cos5", "时装5"),
        new KeyValuePair<string,string>("dress", "裙装"),
        new KeyValuePair<string,string>("skirt", "短裙"),
        new KeyValuePair<string,string>("robe", "浴袍"),
        new KeyValuePair<string,string>("dance", "舞蹈"),
        new KeyValuePair<string,string>("idle", "待机动作"),
        new KeyValuePair<string,string>("pose", "姿势"),
        new KeyValuePair<string,string>("foam", "泡沫浴"),
        new KeyValuePair<string,string>("bath", "浴室"),
        new KeyValuePair<string,string>("shower", "淋浴"),
        new KeyValuePair<string,string>("texture", "贴图"),
        new KeyValuePair<string,string>("patch", "补丁"),
        new KeyValuePair<string,string>("alt", "变体"),
        new KeyValuePair<string,string>("miko", "巫女"),
        new KeyValuePair<string,string>("cat", "猫系"),
        new KeyValuePair<string,string>("fox", "狐系"),
        new KeyValuePair<string,string>("base", "基础"),
        new KeyValuePair<string,string>("lang", "语言"),
        new KeyValuePair<string,string>("enemy", "敌人"),
        new KeyValuePair<string,string>("boss", "BOSS")
    };

    static string TagOf(string name)
    {
        var rest = name.ToLowerInvariant();
        var hits = new List<string>();
        foreach (var kv in Tags)
        {
            if (rest.Contains(kv.Key))
            {
                if (!hits.Contains(kv.Value)) hits.Add(kv.Value);
                rest = rest.Replace(kv.Key, "");
            }
        }
        return hits.Count == 0 ? "" : string.Join("·", hits.Take(3));
    }

    const string PaksRoot = @"D:\尘白mod\Rain Mods\paks";
    const string ModsDir = @"D:\尘白禁区PC单机版\SnowBreakS1\Game\Content\Paks\mods";
    const string CleanSnapshot = @"D:\尘白禁区PC单机版\SnowBreakS1\Game\Content\Paks\mods_backup_20261202";
    const string ManifestPath = ModsDir + "\\_换装记录.json";

    ListBox charList, setList;
    CheckedListBox modList;
    TextBox log, search;
    Label infoChar, infoSet, infoMods;
    int shownMods = 0;

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new ModManager());
    }

    Image bgImage;

    static Image LoadBackground()
    {
        var dirs = new[] { @"D:\尘白mod\_管理器", Path.GetDirectoryName(Application.ExecutablePath) };
        var subs = new[] { "", "assets" };
        foreach (var n in new[] { "bg.png", "bg.jpg", "bg.jpeg", "背景.png", "背景.jpg" })
        foreach (var dir in dirs)
        foreach (var sub in subs)
        {
            var p = Path.Combine(dir, sub, n);
            if (!File.Exists(p)) continue;
            try
            {
                using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read))
                using (var tmp = Image.FromStream(fs))
                    return new Bitmap(tmp);
            }
            catch { }
        }
        return null;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (bgImage == null) { base.OnPaintBackground(e); return; }
        var g = e.Graphics;
        if (BgLayer.Full != null) g.DrawImageUnscaled(BgLayer.Full, 0, 0);
        else base.OnPaintBackground(e);
    }

    public ModManager()
    {
        FormBorderStyle = FormBorderStyle.None;
        ClientSize = new Size(1240, 730);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = T.Bg;
        ForeColor = T.Text;
        Font = T.F9;
        DoubleBuffered = true;
        bgImage = LoadBackground();
        BgLayer.Render(this, bgImage);

        BuildTitleBar();
        BuildColumns();
        BuildButtons();

        LoadCharacters();
        LoadMods();
    }

    void BuildTitleBar()
    {
        var bar = new Panel();
        bar.Height = 46;
        bar.Dock = DockStyle.Top;
        bar.BackColor = T.TitleBg;
        bar.MouseDown += DragWindow;
        Controls.Add(bar);

        var dot = new Panel();
        dot.Size = new Size(6, 20);
        dot.BackColor = T.Accent;
        dot.Location = new Point(8, 13);
        bar.Controls.Add(dot);

        var title = new Label();
        title.Text = "尘白 mod 管理器";
        title.Font = T.F13;
        title.ForeColor = T.Text;
        title.AutoSize = true;
        title.Location = new Point(22, 12);
        title.MouseDown += DragWindow;
        bar.Controls.Add(title);

        var credit = new Label();
        credit.Text = "@kloloya";
        credit.Font = T.F9;
        credit.ForeColor = T.Accent;
        credit.AutoSize = true;
        credit.Location = new Point(title.Right + 10, 16);
        credit.Cursor = Cursors.Hand;
        credit.MouseDown += DragWindow;
        bar.Controls.Add(credit);

        var close = new Label();
        close.Text = "×";
        close.Font = new Font("Microsoft YaHei UI", 14F);
        close.ForeColor = T.Muted;
        close.Size = new Size(42, 30);
        close.TextAlign = ContentAlignment.MiddleCenter;
        close.Location = new Point(ClientSize.Width - 50, 8);
        close.Cursor = Cursors.Hand;
        close.MouseEnter += (s, e) => { close.ForeColor = T.AccentHot; close.BackColor = T.Panel2; };
        close.MouseLeave += (s, e) => { close.ForeColor = T.Muted; close.BackColor = Color.Transparent; };
        close.Click += (s, e) => Close();
        bar.Controls.Add(close);

        var min = new Label();
        min.Text = "—";
        min.Font = new Font("Microsoft YaHei UI", 12F);
        min.ForeColor = T.Muted;
        min.Size = new Size(42, 30);
        min.TextAlign = ContentAlignment.MiddleCenter;
        min.Location = new Point(ClientSize.Width - 92, 8);
        min.Cursor = Cursors.Hand;
        min.MouseEnter += (s, e) => { min.ForeColor = T.AccentHot; min.BackColor = T.Panel2; };
        min.MouseLeave += (s, e) => { min.ForeColor = T.Muted; min.BackColor = Color.Transparent; };
        min.Click += (s, e) => WindowState = FormWindowState.Minimized;
        bar.Controls.Add(min);
    }

    void BuildColumns()
    {
        AddLabel("角色", 18, 74);
        AddBtn("编辑角色名", 96, 57, 92, 24, false, (s, e) =>
        {
            try
            {
                var p = CharMapPath();
                if (!File.Exists(p)) File.WriteAllText(p, "# 角色名对照表： 目录名=中文名\n", new UTF8Encoding(false));
                Process.Start("notepad.exe", "\"" + p + "\"");
            }
            catch (Exception ex) { Log("打开对照表失败: " + ex.Message); }
        });
        AddLabel("可选的套", 196, 74);
        AddLabel("已装 mods", 712, 76);

        charList = MakeList(18, 104, 170, 412);
        charList.SelectedIndexChanged += (s, e) => LoadSets();
        Controls.Add(charList);

        setList = MakeList(196, 104, 260, 412);
        setList.SelectionMode = SelectionMode.MultiExtended;
        setList.SelectedIndexChanged += (s, e) => ShowPreview();
        setList.DoubleClick += (s, e) => ApplyOutfit();
        Controls.Add(setList);

        modList = new CheckedListBox();
        modList.Location = new Point(464, 104);
        modList.Size = new Size(380, 412);
        modList.BackColor = T.Panel;
        modList.ForeColor = T.Text;
        modList.BorderStyle = BorderStyle.None;
        modList.Font = T.F9;
        modList.CheckOnClick = true;

        var tip = new ToolTip();
        tip.AutoPopDelay = 8000;
        tip.InitialDelay = 350;
        setList.MouseMove += (ss, ee) =>
        {
            int i = setList.IndexFromPoint(ee.Location);
            if (i >= 0) tip.SetToolTip(setList, setList.Items[i].ToString());
        };
        modList.MouseMove += (ss, ee) =>
        {
            int i = modList.IndexFromPoint(ee.Location);
            if (i >= 0) tip.SetToolTip(modList, modList.Items[i].ToString());
        };
        modList.ItemHeight = 26;
        modList.DrawMode = DrawMode.OwnerDrawFixed;
        modList.DrawItem += (ss, ee) =>
        {
            if (ee.Index < 0) return;
            var g2 = ee.Graphics;
            var r2 = ee.Bounds;
            bool sel2 = (ee.State & DrawItemState.Selected) == DrawItemState.Selected;
            if (sel2)
                using (var b2 = new SolidBrush(Color.FromArgb(60, 226, 59, 59))) g2.FillRectangle(b2, r2);
            bool chk = modList.GetItemChecked(ee.Index);
            var box = new Rectangle(r2.X + 3, r2.Y + (r2.Height - 13) / 2, 13, 13);
            using (var pen2 = new Pen(Color.FromArgb(150, 150, 162))) g2.DrawRectangle(pen2, box);
            if (chk)
                using (var b3 = new SolidBrush(T.Accent))
                    g2.FillRectangle(b3, box.X + 3, box.Y + 3, 7, 7);
            var txt2 = modList.Items[ee.Index].ToString();
            TextRenderer.DrawText(g2, txt2, modList.Font,
                new Rectangle(r2.X + 22, r2.Y, r2.Width - 28, r2.Height), T.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        Controls.Add(modList);

        search = new TextBox();
        search.Location = new Point(464, 74);
        search.Size = new Size(240, 24);
        search.BackColor = T.Panel2;
        search.ForeColor = T.Text;
        search.BorderStyle = BorderStyle.FixedSingle;
        search.TextChanged += (s, e) => FilterMods();
        Controls.Add(search);

        infoChar = MakeInfo(18, 520, 170);
        infoSet = MakeInfo(196, 520, 260);
        infoMods = MakeInfo(854, 76, 366);

        BuildContextMenus();
    }

    void BuildContextMenus()
    {
        // 右键先选中
        charList.MouseDown += (s, e) =>
        {
            if (e.Button == MouseButtons.Right)
            {
                int i = charList.IndexFromPoint(e.Location);
                if (i >= 0) charList.SelectedIndex = i;
            }
        };
        setList.MouseDown += (s, e) =>
        {
            if (e.Button == MouseButtons.Right)
            {
                int i = setList.IndexFromPoint(e.Location);
                if (i >= 0) setList.SelectedIndex = i;
            }
        };
        modList.MouseDown += (s, e) =>
        {
            if (e.Button == MouseButtons.Right)
            {
                int i = modList.IndexFromPoint(e.Location);
                if (i >= 0) modList.SelectedIndex = i;
            }
        };

        var charMenu = DarkMenu();
        charMenu.Items.Add("取消选中", null, (s, e) => Deselect(charList));
        charMenu.Items.Add("随机换一套（本角色）", null, (s, e) => RandomizeCharacter(false));
        charMenu.Items.Add("全部角色随机换装", null, (s, e) => RandomizeCharacter(true));
        charMenu.Items.Add("禁用该角色所有服装（保留动作）", null, (s, e) => DisableAllOutfits());
        charMenu.Items.Add("硬禁用该角色全部（按名字匹配，含仓库外的）", null, (s, e) => DisableAllByName());
        charMenu.Items.Add("清空该角色的 mod", null, (s, e) => ClearCharacter());
        charMenu.Items.Add("打开该角色的仓库目录", null, (s, e) =>
        {
            var ci = charList.SelectedItem as CharItem;
            if (ci == null) return;
            var dir = Path.Combine(PaksRoot, ci.Folder);
            try { Process.Start("explorer.exe", "\"" + dir + "\""); } catch { }
        });
        charList.ContextMenuStrip = charMenu;

        var setMenu = DarkMenu();
        setMenu.Items.Add("取消选中", null, (s, e) => { Deselect(setList); infoSet.Text = ""; });
        setMenu.Items.Add("装这一套", null, (s, e) => ApplyOutfit());
        setMenu.Items.Add("只留这一套（同角色其他服装全禁用）", null, (s, e) => KeepOnlyThis());
        setMenu.Items.Add("打开该套文件夹", null, (s, e) =>
        {
            var ci = charList.SelectedItem as CharItem;
            var si = setList.SelectedItem as SetItem;
            if (ci == null || si == null) return;
            var dir = Path.Combine(PaksRoot, ci.Folder, si.Folder);
            try { Process.Start("explorer.exe", "\"" + dir + "\""); } catch { }
        });
        setList.ContextMenuStrip = setMenu;

        var modMenu = DarkMenu();
        modMenu.Items.Add("从 mods 里删除这一项", null, (s, e) =>
        {
            if (modList.SelectedIndex < 0) return;
            var display = modList.Items[modList.SelectedIndex].ToString();
            var hit = FindPakFiles(display);
            if (hit.Length == 0) return;
            if (MessageBox.Show(this, "从 mods 删除：\n" + Path.GetFileName(hit[0]) + "？\n\n（仓库里的原件不受影响）", "确认", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            foreach (var f in hit) { try { File.Delete(f); } catch { } }
            Log("删除 " + Path.GetFileName(hit[0]));
            LoadMods();
        });
        modMenu.Items.Add("打开 mods 目录", null, (s, e) => { try { Process.Start("explorer.exe", ModsDir); } catch { } });
        modList.ContextMenuStrip = modMenu;
    }

    void Deselect(ListBox lb)
    {
        for (int i = 0; i < lb.Items.Count; i++) lb.SetSelected(i, false);
        lb.ClearSelected();
        lb.SelectedIndex = -1;
        lb.Invalidate();
        lb.Update();
    }

    ContextMenuStrip DarkMenu()
    {
        var m = new ContextMenuStrip();
        m.Renderer = new ToolStripProfessionalRenderer(new DarkMenuTable());
        m.BackColor = T.Panel;
        m.ForeColor = T.Text;
        m.Font = T.F9;
        m.ShowImageMargin = false;
        m.Opening += (s, e) => { foreach (ToolStripItem it in m.Items) { it.BackColor = T.Panel; it.ForeColor = T.Text; } };
        return m;
    }

    string[] FindPakFiles(string displayName)
    {
        return Directory.GetFiles(ModsDir).Where(f =>
        {
            var n = Path.GetFileName(f);
            var b = n.EndsWith(".dis", StringComparison.OrdinalIgnoreCase) ? n.Substring(0, n.Length - 4) : n;
            return b.Replace("_P.pak", "").Equals(displayName, StringComparison.OrdinalIgnoreCase);
        }).ToArray();
    }

    void BuildButtons()
    {
        AddBtn("装这一套", 196, 556, 150, 28, true, (s, e) => ApplyOutfit());
        AddBtn("装选中的多个", 354, 556, 166, 28, false, (s, e) => ApplySelected());
        AddBtn("清空该角色", 18, 556, 170, 28, false, (s, e) => ClearCharacter());

        AddBtn("随机换装", 600, 556, 150, 28, false, (s, e) => RandomizeCharacter(true));
        AddBtn("应用勾选", 758, 556, 150, 28, false, (s, e) => ApplyToggles());
        AddBtn("全部启用", 916, 556, 150, 28, false, (s, e) => SetAllMods(true));
        AddBtn("全部禁用", 1074, 556, 142, 28, false, (s, e) => SetAllMods(false));

        AddBtn("安装…", 600, 590, 150, 28, false, (s, e) => PickAndInstall());
        AddBtn("全部清空", 758, 590, 150, 28, false, (s, e) => ResetAll());
        AddBtn("打开目录", 916, 590, 150, 28, false, (s, e) => { try { Process.Start("explorer.exe", ModsDir); } catch { } });
        AddBtn("刷新", 1074, 590, 146, 28, false, (s, e) => { LoadCharacters(); LoadMods(); });

        log = new TextBox();
        log.Multiline = true;
        log.ReadOnly = true;
        log.ScrollBars = ScrollBars.Vertical;
        log.Location = new Point(18, 630);
        log.Size = new Size(1204, 22);
        log.BackColor = T.Panel2;
        log.ForeColor = T.Muted;
        log.BorderStyle = BorderStyle.None;
        log.Font = new Font("Consolas", 8.5F);
        Controls.Add(log);
    }

    void AddLabel(string text, int x, int y)
    {
        var l = new Label();
        l.Text = text;
        l.AutoSize = true;
        l.ForeColor = T.Muted;
        l.Font = T.F9;
        l.Location = new Point(x, y);
        Controls.Add(l);
    }

    Label MakeInfo(int x, int y, int w)
    {
        var l = new Label();
        l.Location = new Point(x, y);
        l.Size = new Size(w, 34);
        l.ForeColor = T.Muted;
        l.Font = new Font("Microsoft YaHei UI", 8.5F);
        Controls.Add(l);
        return l;
    }

    void AddBtn(string text, int x, int y, int w, int h, bool accent, EventHandler handler)
    {
        var b = new RoundButton();
        b.Text = text;
        b.Location = new Point(x, y);
        b.Size = new Size(w, h);
        b.Accent = accent;
        b.Click += handler;
        Controls.Add(b);
    }

    ListBox MakeList(int x, int y, int w, int h)
    {
        var lb = new ListBox();
        lb.Location = new Point(x, y);
        lb.Size = new Size(w, h);
        lb.BackColor = T.Panel;
        lb.ForeColor = T.Text;
        lb.BorderStyle = BorderStyle.None;
        lb.Font = T.F9;
        lb.ItemHeight = 26;
        lb.DrawMode = DrawMode.OwnerDrawFixed;
        lb.DrawItem += (s, e) =>
        {
            if (e.Index < 0) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool sel = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            var r = new Rectangle(4, e.Bounds.Y, lb.Width - 8, e.Bounds.Height - 2);
            if (sel)
            {
                using (var b = new SolidBrush(T.Sel)) g.FillRectangle(b, r);
                using (var pen = new Pen(T.Accent)) g.DrawRectangle(pen, r);
            }
            var itemText = lb.Items[e.Index].ToString();
            var itemColor = sel ? T.Text
                : (itemText.StartsWith("●") ? Color.FromArgb(16, 140, 78) : T.Muted);
            TextRenderer.DrawText(g, itemText, lb.Font,
                new Rectangle(r.X + 10, r.Y, r.Width - 14, r.Height),
                itemColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);        };
        return lb;
    }

    void DragWindow(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 0x2, 0);
        }
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ReleaseCapture();
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    void Log(string text)
    {
        log.AppendText(text + "\r\n");
        log.SelectionStart = log.TextLength;
        log.ScrollToCaret();
    }

    // ---------- 左侧：角色 / 套 ----------
    void LoadCharacters()
    {
        charList.Items.Clear();
        if (!Directory.Exists(PaksRoot)) { Log("[错误] 找不到 " + PaksRoot); return; }
        foreach (var d in Directory.GetDirectories(PaksRoot).OrderBy(x => Path.GetFileName(x)))
        {
            var folder = Path.GetFileName(d);
            string cn;
            var display = CharCn.TryGetValue(folder, out cn) ? cn + "  ·  " + folder : folder;
            charList.Items.Add(new CharItem { Folder = folder, Display = display });
        }
        if (charList.Items.Count > 0) charList.SelectedIndex = 0;
    }

    void LoadSets()
    {
        setList.Items.Clear();
        var ci = charList.SelectedItem as CharItem;
        if (ci == null) return;
        var dir = Path.Combine(PaksRoot, ci.Folder);
        if (!Directory.Exists(dir)) return;

        var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var enabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (Directory.Exists(ModsDir))
        {
            foreach (var f in Directory.GetFiles(ModsDir))
            {
                var n = Path.GetFileName(f);
                if (n.EndsWith(".dis", StringComparison.OrdinalIgnoreCase))
                {
                    installed.Add(n.Substring(0, n.Length - 4));
                }
                else
                {
                    installed.Add(n);
                    enabled.Add(n);
                }
            }
        }

        foreach (var d in Directory.GetDirectories(dir).OrderBy(x => Path.GetFileName(x)))
        {
            var folder = Path.GetFileName(d);
            var tag = TagOf(folder);
            var paks = Directory.GetFiles(d, "*.pak", SearchOption.AllDirectories).Select(p => Path.GetFileName(p)).ToArray();
            var anyEnabled = paks.Any(p => enabled.Contains(p));
            var anyInstalled = paks.Any(p => installed.Contains(p));
            var mark = anyEnabled ? "● " : (anyInstalled ? "○ " : "   ");
            var display = mark + folder + (tag.Length > 0 ? "    【" + tag + "】" : "");
            setList.Items.Add(new SetItem { Folder = folder, Display = display });
        }
        infoChar.Text = ci.Display + "    " + setList.Items.Count + " 套";
        if (setList.Items.Count > 0) setList.SelectedIndex = 0;
    }

    void ShowPreview()
    {
        var si = setList.SelectedItem as SetItem;
        var ci = charList.SelectedItem as CharItem;
        if (si == null || ci == null) return;
        var dir = Path.Combine(PaksRoot, ci.Folder, si.Folder);
        if (!Directory.Exists(dir)) return;
        var paks = Directory.GetFiles(dir, "*.pak", SearchOption.AllDirectories);
        long size = paks.Sum(p => new FileInfo(p).Length);
        var tag = TagOf(si.Folder);
        var extra = tag.Length > 0 ? "  ·  " + tag : "";
        infoSet.Text = string.Format("{0} 个 pak · {1} MB{2}", paks.Length, Math.Round(size / 1048576.0, 1), extra);
    }

    // ---------- 右侧：已装 mods ----------
    void LoadMods()
    {
        modList.Items.Clear();
        if (!Directory.Exists(ModsDir)) return;
        var names = new List<string>();
        foreach (var f in Directory.GetFiles(ModsDir))
        {
            var n = Path.GetFileName(f);
            bool dis = n.EndsWith(".dis", StringComparison.OrdinalIgnoreCase);
            var b = dis ? n.Substring(0, n.Length - 4) : n;
            if (!b.EndsWith(".pak", StringComparison.OrdinalIgnoreCase)) continue;
            if (!names.Contains(b)) names.Add(b);
        }
        names.Sort(StringComparer.OrdinalIgnoreCase);
        foreach (var n in names)
        {
            bool enabled = File.Exists(Path.Combine(ModsDir, n));
            modList.Items.Add(n.Replace("_P.pak", ""), enabled);
        }
        FilterMods();
    }

    void FilterMods()
    {
        var kw = (search.Text ?? "").Trim().ToLower();
        // CheckedListBox 不支持过滤，简单重建
        var snapshot = new List<Tuple<string, bool>>();
        for (int i = 0; i < modList.Items.Count; i++)
            snapshot.Add(Tuple.Create(modList.Items[i].ToString(), modList.GetItemCheckState(i) == CheckState.Checked));

        modList.Items.Clear();
        int on = 0;
        foreach (var kv in snapshot)
        {
            if (kw.Length > 0 && !kv.Item1.ToLower().Contains(kw)) continue;
            modList.Items.Add(kv.Item1, kv.Item2);
            if (kv.Item2) on++;
        }
        shownMods = modList.Items.Count;
        infoMods.Text = string.Format("显示 {0} 个 · 启用 {1}", modList.Items.Count, on);
    }

    void SetAllMods(bool on)
    {
        for (int i = 0; i < modList.Items.Count; i++) modList.SetItemChecked(i, on);
        infoMods.Text = string.Format("显示 {0} 个 · 启用 {1}", modList.Items.Count, on ? modList.Items.Count : 0);
    }

    void ApplyToggles()
    {
        int changed = 0;
        for (int i = 0; i < modList.Items.Count; i++)
        {
            var baseName = modList.Items[i].ToString();
            // 还原成真实文件名
            var candidates = Directory.GetFiles(ModsDir).Where(f =>
            {
                var n = Path.GetFileName(f);
                var b = n.EndsWith(".dis", StringComparison.OrdinalIgnoreCase) ? n.Substring(0, n.Length - 4) : n;
                return b.Replace("_P.pak", "").Equals(baseName, StringComparison.OrdinalIgnoreCase);
            }).ToArray();
            if (candidates.Length == 0) continue;

            bool want = modList.GetItemCheckState(i) == CheckState.Checked;
            var target = candidates[0];
            bool isEnabled = !target.EndsWith(".dis", StringComparison.OrdinalIgnoreCase);
            if (isEnabled == want) continue;
            try
            {
                if (want) File.Move(target, target.Substring(0, target.Length - 4));
                else File.Move(target, target + ".dis");
                changed++;
            }
            catch (Exception ex) { Log("改名失败 " + Path.GetFileName(target) + " · " + ex.Message); }
        }
        Log("应用勾选：改动 " + changed + " 处");
        LoadMods();
    }

    // ---------- 安装 / 换装 ----------
    Dictionary<string, List<string>> LoadManifest()
    {
        var dict = new Dictionary<string, List<string>>();
        try
        {
            if (!File.Exists(ManifestPath)) return dict;
            foreach (var line in File.ReadAllText(ManifestPath, Encoding.UTF8).Split('\n'))
            {
                var t = line.Trim();
                if (t.Length == 0) continue;
                var parts = t.Split('|');
                if (parts.Length != 2) continue;
                dict[parts[0]] = parts[1].Split(';').Where(x => x.Length > 0).ToList();
            }
        }
        catch { }
        return dict;
    }

    void SaveManifest(Dictionary<string, List<string>> dict)
    {
        try
        {
            var sb = new StringBuilder();
            foreach (var kv in dict) sb.Append(kv.Key).Append('|').Append(string.Join(";", kv.Value)).Append('\n');
            File.WriteAllText(ManifestPath, sb.ToString(), new UTF8Encoding(false));
        }
        catch { }
    }

    int RemoveCharacter(string charName)
    {
        int removed = 0;
        var manifest = LoadManifest();
        if (!manifest.ContainsKey(charName)) return 0;
        foreach (var name in manifest[charName].ToArray())
        {
            var p = Path.Combine(ModsDir, name);
            foreach (var f in new[] { p, p + ".dis" })
                if (File.Exists(f)) { try { File.Delete(f); removed++; } catch { } }
        }
        manifest.Remove(charName);
        SaveManifest(manifest);
        return removed;
    }

    static readonly string LogFile = @"D:\尘白mod\_管理器日志.txt";

    static void LogError(string where, Exception ex)
    {
        try
        {
            File.AppendAllText(LogFile,
                DateTime.Now.ToString("HH:mm:ss") + "  [" + where + "] " + ex + "\r\n\r\n", Encoding.UTF8);
        }
        catch { }
    }

    void ApplyOutfit()
    {
        try
        {
            ApplyOutfitCore();
        }
        catch (Exception ex)
        {
            LogError("ApplyOutfit", ex);
            Log("装失败: " + ex.Message);
            MessageBox.Show(this, "装失败：\n" + ex.Message + "\n\n详细信息已写入：\n" + LogFile, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void AutoAvoid(string[] targets)
    {
        try
        {
            var enabled = Directory.GetFiles(ModsDir, "*.pak").Select(Path.GetFileName).ToArray();
            var tset = new HashSet<string>(targets, StringComparer.OrdinalIgnoreCase);
            var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in enabled)
            {
                foreach (var a in PakIndex.Assets(Path.Combine(ModsDir, f)))
                {
                    List<string> lst;
                    if (!map.TryGetValue(a, out lst)) { lst = new List<string>(); map[a] = lst; }
                    lst.Add(f);
                }
            }
            var targetAssets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in targets)
            {
                var full = Path.Combine(ModsDir, t);
                if (!File.Exists(full)) continue;
                foreach (var a in PakIndex.Assets(full)) targetAssets.Add(a);
            }
            var victims = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in targetAssets)
            {
                List<string> ps;
                if (!map.TryGetValue(a, out ps)) continue;
                foreach (var p in ps) if (!tset.Contains(p)) victims.Add(p);
            }
            int n = 0;
            foreach (var v in victims)
            {
                var f = Path.Combine(ModsDir, v);
                if (!File.Exists(f)) continue;
                try { File.Move(f, f + ".dis"); n++; } catch { }
            }
            if (n > 0) Log("自动避让：禁用了 " + n + " 个冲突 pak");
        }
        catch (Exception ex) { Log("自动避让失败: " + ex.Message); }
    }

    void ApplyOutfitCore()
    {
        var si = setList.SelectedItem as SetItem;
        var ci = charList.SelectedItem as CharItem;
        if (si == null || ci == null)
        {
            MessageBox.Show(this, "先在左边选一个角色，再在中间选一套。", "还差一步", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var charName = ci.Folder;
        var setName = si.Folder;
        var dir = Path.Combine(PaksRoot, charName, setName);
        var paks = Directory.GetFiles(dir, "*.pak", SearchOption.AllDirectories);
        if (paks.Length == 0) { Log("这套里没有 pak"); return; }

        var removed = RemoveCharacter(charName);
        int copied = 0;
        var installed = new List<string>();
        foreach (var p in paks)
        {
            var target = Path.Combine(ModsDir, Path.GetFileName(p));
            try { File.Copy(p, target, true); copied++; installed.Add(Path.GetFileName(p)); }
            catch (Exception ex) { Log("复制失败 " + Path.GetFileName(p) + " · " + ex.Message); }
        }
        AutoAvoid(installed.ToArray());
        var manifest = LoadManifest();
        manifest[charName] = installed;
        SaveManifest(manifest);
        Log(string.Format("【{0}】{1} → 移除旧 {2}，复制 {3}", ci.Display, setName, removed, copied));
        LoadMods();
        LoadSets();
    }

    void ApplySelected()
    {
        try
        {
            ApplySelectedCore();
        }
        catch (Exception ex)
        {
            LogError("ApplySelected", ex);
            Log("装失败: " + ex.Message);
            MessageBox.Show(this, "装失败：\n" + ex.Message + "\n\n日志：\n" + LogFile, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void ApplySelectedCore()
    {
        var ci = charList.SelectedItem as CharItem;
        if (ci == null) return;
        var sets = setList.SelectedItems.OfType<SetItem>().ToList();
        if (sets.Count == 0) { Log("先按住 Ctrl 多选几套"); return; }

        var manifest = LoadManifest();
        if (!manifest.ContainsKey(ci.Folder)) manifest[ci.Folder] = new List<string>();
        var installed = manifest[ci.Folder];
        int copied = 0, files = 0;
        foreach (var si in sets)
        {
            var dir = Path.Combine(PaksRoot, ci.Folder, si.Folder);
            if (!Directory.Exists(dir)) continue;
            foreach (var p in Directory.GetFiles(dir, "*.pak", SearchOption.AllDirectories))
            {
                var target = Path.Combine(ModsDir, Path.GetFileName(p));
                try
                {
                    File.Copy(p, target, true);
                    files++;
                    if (!installed.Contains(Path.GetFileName(p))) installed.Add(Path.GetFileName(p));
                }
                catch (Exception ex) { Log("复制失败 " + Path.GetFileName(p) + " · " + ex.Message); }
            }
            copied++;
        }
        SaveManifest(manifest);
        Log(string.Format("【{0}】装了选中的 {1} 套，共 {2} 个 pak（没有删除任何旧文件）", ci.Display, copied, files));
        LoadMods();
        LoadSets();
    }

    class SetInfo
    {
        public string Name;
        public string[] Paks;
        public bool Anim;
    }

    List<SetInfo> GetSets(string charFolder)
    {
        var result = new List<SetInfo>();
        var dir = Path.Combine(PaksRoot, charFolder);
        if (!Directory.Exists(dir)) return result;
        foreach (var d in Directory.GetDirectories(dir))
        {
            var paks = Directory.GetFiles(d, "*.pak", SearchOption.AllDirectories)
                                .Select(p => Path.GetFileName(p)).ToArray();
            if (paks.Length == 0) continue;
            result.Add(new SetInfo
            {
                Name = Path.GetFileName(d),
                Paks = paks,
                Anim = System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(d),
                    @"(?i)dance|idle|pose|bath|shower|foam|playing|riding|stretch|sleep|sit|walk|anim|scene|UI")
            });
        }
        return result;
    }

    readonly Random rnd = new Random();

    bool IsDormOnly(SetInfo set)
    {
        if (System.Text.RegularExpressions.Regex.IsMatch(set.Name, @"(?i)宿舍|dorm|house")) return true;
        bool nameLooksNude = System.Text.RegularExpressions.Regex.IsMatch(set.Name, @"(?i)nude|semi|topless|裸");
        if (!nameLooksNude) return false;
        foreach (var pak in set.Paks)
        {
            var full = Path.Combine(ModsDir, pak);
            if (!File.Exists(full)) full += ".dis";
            if (!File.Exists(full)) continue;
            foreach (var a in PakIndex.Assets(full))
                if (a.IndexOf("_h_body01", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }
    void RandomizeCharacter(bool all)
    {
        var targets = new List<CharItem>();
        if (all)
        {
            foreach (var o in charList.Items) { var it = o as CharItem; if (it != null) targets.Add(it); }
        }
        else
        {
            var ci = charList.SelectedItem as CharItem;
            if (ci != null) targets.Add(ci);
        }
        if (targets.Count == 0) return;

        int chars = 0;
        var pickLog = new List<string>();
        foreach (var ci in targets)
        {
            // 基础/通用不参与，保持不动；杂项/BOSS 全开
            if (ci.Folder == "Base") { pickLog.Add(ci.Display + " → 跳过（保持不动）"); continue; }
            if (ci.Folder == "Mods" || ci.Folder == "Boss enemy")
            {
                int on = 0;
                foreach (var s in GetSets(ci.Folder))
                    foreach (var pak in s.Paks)
                    {
                        var dis = Path.Combine(ModsDir, pak + ".dis");
                        if (File.Exists(dis)) { try { File.Move(dis, Path.Combine(ModsDir, pak)); on++; } catch { } }
                    }
                pickLog.Add(ci.Display + " → 全部启用（" + on + " 个）");
                continue;
            }

            var sets = GetSets(ci.Folder);
            int skippedDorm = 0;
            var pool = sets.Where(x =>
            {
                if (x.Anim) return false;
                if (!x.Paks.Any(p => File.Exists(Path.Combine(ModsDir, p)) || File.Exists(Path.Combine(ModsDir, p + ".dis")))) return false;
                if (IsDormOnly(x)) { skippedDorm++; return false; }
                return true;
            }).ToList();
            if (pool.Count == 0) continue;

            var pick = pool[rnd.Next(pool.Count)];
            foreach (var s in sets)
            {
                bool keep = s.Name == pick.Name || s.Anim;
                foreach (var pak in s.Paks)
                {
                    var en = Path.Combine(ModsDir, pak);
                    var dis = en + ".dis";
                    try
                    {
                        if (keep) { if (File.Exists(dis)) File.Move(dis, en); }
                        else { if (File.Exists(en)) File.Move(en, dis); }
                    }
                    catch { }
                }
            }
            chars++;
            pickLog.Add(ci.Display + " → " + pick.Name + (skippedDorm > 0 ? "  (跳过宿舍裸皮 " + skippedDorm + " 个)" : ""));
        }
        Log("随机换装 " + chars + " 个角色");
        foreach (var l in pickLog.Take(30)) Log("   " + l);
        LoadMods();
        LoadSets();
    }

    void KeepOnlyThis()
    {
        var ci = charList.SelectedItem as CharItem;
        var si = setList.SelectedItem as SetItem;
        if (ci == null || si == null) return;
        int on = 0, off = 0;
        foreach (var set in GetSets(ci.Folder))
        {
            bool keep = set.Name == si.Folder || set.Anim;
            foreach (var pak in set.Paks)
            {
                var enabledPath = Path.Combine(ModsDir, pak);
                var disPath = enabledPath + ".dis";
                try
                {
                    if (keep)
                    {
                        if (File.Exists(disPath)) { File.Move(disPath, enabledPath); on++; }
                    }
                    else
                    {
                        if (File.Exists(enabledPath)) { File.Move(enabledPath, disPath); off++; }
                    }
                }
                catch { }
            }
        }
        var chosenSet = GetSets(ci.Folder).FirstOrDefault(x => x.Name == si.Folder);
        AutoAvoid(chosenSet != null ? chosenSet.Paks : new string[0]);
        Log(string.Format("【{0}】只留「{1}」：启用 {2}，禁用 {3}（动作类保留）", ci.Display, si.Folder, on, off));
        LoadMods();
        LoadSets();
    }

    void DisableAllOutfits()
    {
        var ci = charList.SelectedItem as CharItem;
        if (ci == null) return;
        int off = 0;
        foreach (var set in GetSets(ci.Folder))
        {
            if (set.Anim) continue;
            foreach (var pak in set.Paks)
            {
                var enabledPath = Path.Combine(ModsDir, pak);
                if (File.Exists(enabledPath))
                {
                    try { File.Move(enabledPath, enabledPath + ".dis"); off++; } catch { }
                }
            }
        }
        Log(string.Format("【{0}】禁用所有服装 {1} 个（动作类保留）", ci.Display, off));
        LoadMods();
        LoadSets();
    }

    void DisableAllByName()
    {
        var ci = charList.SelectedItem as CharItem;
        if (ci == null) return;
        string cn;
        CharCn.TryGetValue(ci.Folder, out cn);
        var tokens = new List<string> { ci.Folder };
        if (!string.IsNullOrEmpty(cn)) tokens.Add(cn);

        int off = 0, fail = 0;
        foreach (var f in Directory.GetFiles(ModsDir).ToArray())
        {
            var n = Path.GetFileName(f);
            if (!n.EndsWith(".pak", StringComparison.OrdinalIgnoreCase)) continue;
            if (!tokens.Any(t => n.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
            try { File.Move(f, f + ".dis"); off++; } catch { fail++; }
        }
        Log(string.Format("【{0}】按名字硬禁用 {1} 个，失败 {2} 个", ci.Display, off, fail));
        LoadMods();
        LoadSets();
    }

    void ClearCharacter()
    {
        var ci = charList.SelectedItem as CharItem;
        if (ci == null) return;
        var charName = ci.Folder;
        if (MessageBox.Show(this, "清空 " + ci.Display + " 的 mod？", "确认", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        var n = RemoveCharacter(charName);
        Log("【" + ci.Display + "】清空 " + n + " 个");
        LoadMods();
    }

    void PickAndInstall()
    {
        using (var dlg = new FolderBrowserDialog())
        {
            dlg.Description = "选择包含 .pak 的文件夹（会进子目录找）";
            if (Directory.Exists(@"D:\尘白mod")) dlg.SelectedPath = @"D:\尘白mod";
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            var paks = Directory.GetFiles(dlg.SelectedPath, "*.pak", SearchOption.AllDirectories);
            int copied = 0, skipped = 0;
            foreach (var p in paks)
            {
                var target = Path.Combine(ModsDir, Path.GetFileName(p));
                if (File.Exists(target) || File.Exists(target + ".dis")) { skipped++; continue; }
                try { File.Copy(p, target); copied++; } catch { }
            }
            Log(string.Format("安装：复制 {0}，跳过 {1}", copied, skipped));
            LoadMods();
        }
    }

    void ResetAll()
    {
        if (!Directory.Exists(CleanSnapshot)) { MessageBox.Show(this, "找不到初始快照", "错误"); return; }
        if (MessageBox.Show(this, "恢复到初始 15 个文件？", "确认", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        try
        {
            var psi = new ProcessStartInfo("robocopy", "\"" + CleanSnapshot + "\" \"" + ModsDir + "\" /MIR /NFL /NDL /NJH /NJS /NP");
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            Process.Start(psi).WaitForExit();
            try { if (File.Exists(ManifestPath)) File.Delete(ManifestPath); } catch { }
            Log("已恢复初始状态");
            LoadMods();
        }
        catch (Exception ex) { Log("恢复失败: " + ex.Message); }
    }
}
