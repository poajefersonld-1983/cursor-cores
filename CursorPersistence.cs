// Implementação de persistência incluída na versão completa de novembro/2026.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

partial class CursorCores {
 const string StartupKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string StartupValue="CursorCores";
 static string ExecutablePath { get { return typeof(CursorCores).Assembly.Location; } }
 static string GuardSuffix { get { return WindowsIdentity.GetCurrent().User.Value; } }
 static string GuardMutexName { get { return @"Local\CursorCores.SizeGuard."+GuardSuffix; } }
 static string GuardStopName { get { return @"Local\CursorCores.StopGuard."+GuardSuffix; } }
 [StructLayout(LayoutKind.Sequential)] struct GuardPoint { public int x,y; }
 [StructLayout(LayoutKind.Sequential)] struct GuardCursorInfo { public int cbSize,flags;public IntPtr cursor;public GuardPoint point; }
 [StructLayout(LayoutKind.Sequential)] struct GuardIconInfo { public int icon;public uint x,y;public IntPtr mask,color; }
 [StructLayout(LayoutKind.Sequential)] struct GuardBitmap { public int type,width,height,widthBytes;public ushort planes,bitsPixel;public IntPtr bits; }
 [DllImport("user32.dll")] static extern bool GetCursorInfo(ref GuardCursorInfo info);
 [DllImport("user32.dll")] static extern IntPtr LoadCursor(IntPtr instance,uint id);
 [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr cursor,out GuardIconInfo info);
 [DllImport("gdi32.dll")] static extern int GetObject(IntPtr bitmap,int count,out GuardBitmap info);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr value);
 static void SetGuardStartup(bool enable){
  using(var key=Registry.CurrentUser.CreateSubKey(StartupKey)){
   if(enable)key.SetValue(StartupValue,"\""+ExecutablePath+"\" --guard",RegistryValueKind.String);
   else key.DeleteValue(StartupValue,false);
  }
 }
 static void StartGuard(){
  SetGuardStartup(true);
  Process.Start(new ProcessStartInfo(ExecutablePath,"--guard"){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(ExecutablePath)});
 }
 static void StopGuard(){
  SetGuardStartup(false);
  try{using(var stop=EventWaitHandle.OpenExisting(GuardStopName))stop.Set();}catch(WaitHandleCannotBeOpenedException){}
 }
 static bool ReadGuardPreferences(out int size,out string directory){
  size=0;directory=null;string path=Path.Combine(data,"preferencias.txt");
  if(!File.Exists(path))return false;
  string[] lines=File.ReadAllLines(path);int argb,style;
  if(lines.Length<3||!int.TryParse(lines[0],out argb)||!int.TryParse(lines[1],out size)||!int.TryParse(lines[2],out style))return false;
  if(Array.IndexOf(SupportedSizes,size)<0||style<0||style>=PointerStyles.Names.Length)return false;
  directory=Path.Combine(data,argb.ToString("X8")+"-"+size+"-s"+style+"-v4");
  return true;
 }
 static bool HasGuardSize(IntPtr cursor,int size){
  GuardIconInfo info;if(cursor==IntPtr.Zero||!GetIconInfo(cursor,out info))return true;
  try{
   GuardBitmap bitmap;IntPtr handle=info.color!=IntPtr.Zero?info.color:info.mask;
   if(GetObject(handle,Marshal.SizeOf(typeof(GuardBitmap)),out bitmap)==0)return true;
   return bitmap.width==size&&bitmap.height==(info.color!=IntPtr.Zero?size:size*2);
  }finally{if(info.color!=IntPtr.Zero)DeleteObject(info.color);if(info.mask!=IntPtr.Zero)DeleteObject(info.mask);}
 }
 static bool GuardRefreshNeeded(int size,string directory){
  GuardCursorInfo current=new GuardCursorInfo();current.cbSize=Marshal.SizeOf(typeof(GuardCursorInfo));
  // Do not unhide or replace a cursor while Computer Use or typing has hidden it.
  if(!GetCursorInfo(ref current)||(current.flags&1)==0)return false;
  using(var key=Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors")){
   if(key==null||!String.Equals(key.GetValue("Arrow","") as string,Path.Combine(directory,files[0]),StringComparison.OrdinalIgnoreCase))return false;
   if(Convert.ToInt32(key.GetValue("CursorBaseSize",size))!=size)return true;
  }
  // Optional Windows roles (pen, pin, person) are not supported on every release.
  for(int i=0;i<15;i++)if(i!=6&&!HasGuardSize(LoadCursor(IntPtr.Zero,cursorIds[i]),size))return true;
  return false;
 }
 static void RunGuard(){
  bool owns=false;
  using(var mutex=new Mutex(false,GuardMutexName)){
   try{
    try{owns=mutex.WaitOne(0,false);}catch(AbandonedMutexException){owns=true;}
    if(!owns)return;
    using(var context=new GuardContext())Application.Run(context);
   }finally{if(owns)mutex.ReleaseMutex();}
  }
 }
 sealed class GuardContext : ApplicationContext {
  readonly NotifyIcon icon;
  readonly ContextMenuStrip menu;
  readonly System.Windows.Forms.Timer timer;
  readonly EventWaitHandle stop;
  DateTime lastAttempt=DateTime.MinValue;
  public GuardContext(){
   stop=new EventWaitHandle(false,EventResetMode.ManualReset,GuardStopName);stop.Reset();
   menu=new ContextMenuStrip();menu.Items.Add("Abrir Cursor Cores",null,(s,e)=>Process.Start(new ProcessStartInfo(ExecutablePath){UseShellExecute=true}));
   menu.Items.Add("Encerrar monitor e desativar início automático",null,(s,e)=>{SetGuardStartup(false);ExitThread();});
   icon=new NotifyIcon{Text="Cursor Cores · monitor de tamanho",Icon=SystemIcons.Application,ContextMenuStrip=menu,Visible=true};
   icon.DoubleClick+=(s,e)=>Process.Start(new ProcessStartInfo(ExecutablePath){UseShellExecute=true});
   timer=new System.Windows.Forms.Timer{Interval=1000};timer.Tick+=Tick;timer.Start();
  }
  void Tick(object sender,EventArgs args){
   if(stop.WaitOne(0)){ExitThread();return;}
   if((DateTime.UtcNow-lastAttempt).TotalSeconds<2)return;
   try{
    int size;string directory;if(!ReadGuardPreferences(out size,out directory)||!Directory.Exists(directory))return;
    if(!GuardRefreshNeeded(size,directory))return;
    lastAttempt=DateTime.UtcNow;
    using(var key=Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))key.SetValue("CursorBaseSize",size,RegistryValueKind.DWord);
    ApplySize(directory,size);
   }catch(Exception ex){
    lastAttempt=DateTime.UtcNow;
    try{File.WriteAllText(Path.Combine(data,"monitor-erro.txt"),DateTime.UtcNow.ToString("O")+"\r\n"+ex.Message);}catch{}
   }
  }
  protected override void ExitThreadCore(){timer.Stop();icon.Visible=false;timer.Dispose();icon.Dispose();menu.Dispose();stop.Dispose();base.ExitThreadCore();}
 }
 static void TestPersistence(){
  string previous=data;string temp=Path.Combine(Path.GetTempPath(),"CursorCores-Guard-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
  try{
   data=temp;int count=0;
   foreach(int size in SupportedSizes){
    File.WriteAllLines(Path.Combine(data,"preferencias.txt"),new[]{Color.Gold.ToArgb().ToString(),size.ToString(),"12"});
    int actual;string directory;if(!ReadGuardPreferences(out actual,out directory)||actual!=size||!directory.EndsWith("-"+size+"-s12-v4"))throw new Exception("Falha nas preferências do monitor: "+size);
    count++;
   }
   File.WriteAllLines(Path.Combine(data,"preferencias.txt"),new[]{"0","31","0"});int invalid;string invalidDirectory;if(ReadGuardPreferences(out invalid,out invalidDirectory))throw new Exception("Tamanho inválido aceito pelo monitor.");
   File.WriteAllText(Path.Combine(root,"verificacao-persistencia.txt"),count+" tamanhos validados pelo leitor do monitor; inicialização e cursores ativos não alterados.");
  }finally{data=previous;Directory.Delete(temp,true);}
 }
}

partial class CursorCores {
    private const string HaloRunValue = "CursorCoresHalo";

    private static bool HaloEnabled() {
        using (var startup = Registry.CurrentUser.OpenSubKey(StartupKey))
            return startup != null && startup.GetValue(HaloRunValue) is string;
    }

    private void AddHaloOption() {
        var option = new CheckBox {
            Text = "Mostrar nuvem azul no ponteiro",
            Location = new Point(24, 291),
            AutoSize = true,
            Checked = HaloEnabled()
        };
        option.Click += (sender, args) => {
            try {
                SetHaloEnabled(option.Checked);
            } catch (Exception error) {
                option.Checked = HaloEnabled();
                MessageBox.Show(error.Message, "Cursor Cores", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
        Controls.Add(option);
    }

    private static void SetHaloEnabled(bool enabled) {
        using (var startup = Registry.CurrentUser.CreateSubKey(StartupKey)) {
            if (!enabled) {
                startup.DeleteValue(HaloRunValue, false);
                return;
            }

            string executable = Application.ExecutablePath;
            startup.SetValue(HaloRunValue, "\"" + executable + "\" --halo", RegistryValueKind.String);
            try {
                using (var process = Process.Start(new ProcessStartInfo(executable, "--halo") {
                    UseShellExecute = false, CreateNoWindow = true
                })) { }
            } catch {
                startup.DeleteValue(HaloRunValue, false);
                throw;
            }
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr context);

    [DllImport("user32.dll")]
    private static extern bool SetProcessDPIAware();

    private static void RunHalo() {
        try { SetProcessDpiAwarenessContext(new IntPtr(-4)); } // Per-monitor DPI awareness v2.
        catch (EntryPointNotFoundException) { SetProcessDPIAware(); }
        using (var mutex = new Mutex(false, @"Local\CursorCoresHalo." + GuardSuffix)) {
            bool acquired;
            try { acquired = mutex.WaitOne(500); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired) return;

            try {
                if (!HaloEnabled()) return;
                using (var halo = new CursorHalo())
                using (var timer = new System.Windows.Forms.Timer { Interval = 16 }) {
                    if (!halo.IsCreated) {
                        Trace.WriteLine("Não foi possível criar a nuvem azul do ponteiro.");
                        return;
                    }
                    var preferenceCheck = Stopwatch.StartNew();
                    timer.Tick += (sender, args) => {
                        if (preferenceCheck.ElapsedMilliseconds >= 250) {
                            if (!HaloEnabled()) {
                                Application.ExitThread();
                                return;
                            }
                            preferenceCheck.Restart();
                        }
                        halo.FollowCursor();
                    };
                    halo.FollowCursor();
                    timer.Start();
                    Application.Run();
                }
            } finally {
                mutex.ReleaseMutex();
            }
        }
    }
}

sealed class CursorHalo : IDisposable {
    private const int Size = 144;
    private const int HotspotX = 66;
    private const int HotspotY = 65;
    private const uint ExtendedStyle = 0x080800A0; // No activation, layered, tool window, click-through.
    private const uint PopupStyle = 0x80000000;
    private const uint MoveWithoutActivation = 0x0011; // SWP_NOACTIVATE | SWP_NOSIZE
    private const uint ShowWindowFlag = 0x0040;
    private const uint NoZOrder = 0x0004;

    [StructLayout(LayoutKind.Sequential)]
    private struct Point {
        public int X, Y;
        public Point(int x, int y) { X = x; Y = y; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Blend {
        public byte Operation, Flags, Opacity, Format;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorInfo {
        public int Size, Flags;
        public IntPtr Cursor;
        public Point Position;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo {
        public uint HeaderSize;
        public int Width, Height;
        public ushort Planes, Bits;
        public uint Compression, ImageSize;
        public int PixelsPerMeterX, PixelsPerMeterY;
        public uint Colors, ImportantColors;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateWindowEx(uint extendedStyle, string className, string title, uint style,
        int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool DestroyWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool GetCursorInfo(ref CursorInfo info);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")]
    private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr screen, ref Point destination,
        ref Point size, IntPtr source, ref Point sourcePoint, uint colorKey, ref Blend blend, uint flags);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr deviceContext);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr deviceContext);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr handle);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr context, IntPtr handle);
    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateDIBSection(IntPtr context, ref BitmapInfo format, uint colors,
        out IntPtr pixels, IntPtr section, uint offset);

    private IntPtr window;
    private bool visible;
    private Point lastPosition;
    public bool IsCreated { get { return window != IntPtr.Zero; } }

    public CursorHalo() {
        Point position = new Point(0, 0);
        window = CreateWindowEx(ExtendedStyle, "Static", "Cursor Cores - Nuvem azul", PopupStyle, position.X, position.Y,
            Size, Size, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        if (window == IntPtr.Zero) return;

        IntPtr context = CreateCompatibleDC(IntPtr.Zero);
        IntPtr image = IntPtr.Zero;
        IntPtr previous = IntPtr.Zero;
        bool drawn = false;
        try {
            if (context == IntPtr.Zero) return;
            var format = new BitmapInfo {
                HeaderSize = (uint)Marshal.SizeOf(typeof(BitmapInfo)), Width = Size, Height = -Size,
                Planes = 1, Bits = 32
            };
            IntPtr pixels;
            image = CreateDIBSection(context, ref format, 0, out pixels, IntPtr.Zero, 0);
            if (image == IntPtr.Zero || pixels == IntPtr.Zero) return;
            byte[] buffer = RenderHalo();
            Marshal.Copy(buffer, 0, pixels, buffer.Length);
            previous = SelectObject(context, image);
            if (previous == IntPtr.Zero || previous == new IntPtr(-1)) return;
            Point origin = new Point(0, 0);
            Point dimensions = new Point(Size, Size);
            var blend = new Blend { Opacity = 255, Format = 1 };
            drawn = UpdateLayeredWindow(window, IntPtr.Zero, ref position, ref dimensions, context,
                ref origin, 0, ref blend, 2);
        } finally {
            if (previous != IntPtr.Zero && previous != new IntPtr(-1)) SelectObject(context, previous);
            if (image != IntPtr.Zero) DeleteObject(image);
            if (context != IntPtr.Zero) DeleteDC(context);
            if (!drawn) Dispose();
        }
    }

    // Premultiplied BGRA for one quadrant, measured over black and white backgrounds.
    // The four quadrants are symmetric. The samples under the reference pointer
    // are filled from the surrounding glow.
    private const string SampledQuadrant =
        "7Zp5e9NGEMYtybZkS75zkZuQ4CTkNLkJhPtuG8pRjkIp8P0/QzW7mtXsanU5ThNaz/PMw9/65X3fmVn84/bIjx9Bfz/ufP92" +
        "3Pn2963O39Bfjzpf/zrq/PX5sP3500H708f99sf3e63373Za797cbL75vdf8/betxm+/bDZ+eb5ef/50rf700Wr90f2V2v27" +
        "Xe/u7SXv9tGie3Sw4B7szld3e7PV3uZMZXNtqrK2esVZ7U443aUxe2lhtLww3ynPz7bLs1Ot0tSVRunKeL04Plorjna8YqdV" +
        "tVrNqtWsV6x6zTFrrm261bJZrZTNilMyHbto2uWiUYYuWUapaBpFaMs0LMss+P8UTGzDKBiFHPUjlU+b8GlxPrtJfGqP7i/L" +
        "fPYX3P2d+epOGp+ZdnnmsvIBNpTP11tcO1+O2l+Qz4f91of3u6F+XvWar4DPy83GS+TzcLX2EPicdL0TxudaTj7Ny8UHuahs" +
        "UDtfDttf/jxo//lp3+ez1/rwx27rj7c7rbevbzZfn243T3/davz6coPzeXKj/kTwue6dHC95x4zPVcJnGvg4Mp+RPvmUzp8P" +
        "MMEWvgr4oHaAj+StHe4txmeT83m2Vn/G+KzUHt5brt27c927c7zoHR9ecw/3rlb3gM/2bGV7Y7qysTbprK1ccVa643Z3ccxe" +
        "BD5znfKclo8b8Klk4GMNng8yEVwCX2Eufz7wvUW0o8vmFxv1F+Ctx6v1xw9Wag/udTmfW4vuLchm4HNzrnpza6ayBXxuTDo3" +
        "gM/1cfs68Lk6Ur7K+LTKM5PN0uREozQxVi+OjXjFEeTTqFiNumPVPcf0cvExBsMHNYMzS/hKyeW3O823r3vN16+2g+zZCLNH" +
        "l81ids1Ve8BnfbqyDnyWJ5xl4HNt1L4GfGB2TbfK04JPjfNpu8V2Vj7ARuYjs2F8Cvn4UCYsb4inuK/aH2nuoHZOtxvMWy82" +
        "Gi+erYfeimSPks3rU5V1mj3AZ36Ez3bGp+Hzqct8IHuy8ilanM2g+FAuoBnhqWDfATZ050HtsFwmc0v1Vpg9bpA91W3MZpY9" +
        "E0H2jNrh7iOypzSu41NzrJpnZ+MTlz15+TAeQaNmIG/AU4KN4qvTrUY0l4O5pfNWcvbYInsoH5xdbdeK8imbLs728+YDOhGt" +
        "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" +
        "z9KFYQ1rWMMa1rCGNaxhDWtYwxqWqH8A";

    private static byte[] RenderHalo() {
        const int channels = 4;
        const int quadrantSize = Size / 2;
        const int quadrantStride = quadrantSize * channels;
        byte[] quadrant = new byte[quadrantSize * quadrantStride];
        using (var packed = new MemoryStream(Convert.FromBase64String(SampledQuadrant)))
        using (var decoded = new System.IO.Compression.DeflateStream(
            packed, System.IO.Compression.CompressionMode.Decompress)) {
            for (int offset = 0; offset < quadrant.Length; ) {
                int read = decoded.Read(quadrant, offset, quadrant.Length - offset);
                if (read == 0) throw new InvalidDataException("Amostra da nuvem azul incompleta.");
                offset += read;
            }
        }

        var pixels = new byte[Size * Size * channels];
        for (int y = 0; y < Size; y++) {
            int sampleRow = (y < quadrantSize ? quadrantSize - 1 - y : y - quadrantSize) * quadrantStride;
            for (int x = 0; x < Size; x++) {
                int sampleColumn = x < quadrantSize ? quadrantSize - 1 - x : x - quadrantSize;
                Buffer.BlockCopy(quadrant, sampleRow + sampleColumn * channels,
                    pixels, (y * Size + x) * channels, channels);
            }
        }
        return pixels;
    }

    public void FollowCursor() {
        var info = new CursorInfo { Size = Marshal.SizeOf(typeof(CursorInfo)) };
        if (!GetCursorInfo(ref info) || (info.Flags & 1) == 0) { // CURSOR_SHOWING
            if (visible) {
                ShowWindow(window, 0);
                visible = false;
            }
            return;
        }

        Point point = info.Position;
        if (visible && point.X == lastPosition.X && point.Y == lastPosition.Y) return;
        uint flags = MoveWithoutActivation | (visible ? NoZOrder : ShowWindowFlag);
        if (SetWindowPos(window, new IntPtr(-1), point.X - HotspotX, point.Y - HotspotY, 0, 0, flags)) {
            lastPosition = point;
            visible = true;
        }
    }

    public void Dispose() {
        if (window == IntPtr.Zero) return;
        DestroyWindow(window);
        window = IntPtr.Zero;
    }
}
