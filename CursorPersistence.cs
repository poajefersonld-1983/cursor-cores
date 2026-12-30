using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;

partial class CursorCores {
 const string GuardMutex="Local\\CursorCoresSizeGuardV1";
 const string GuardEvent="Local\\CursorCoresStopGuardV1";
 const string GuardTaskName="CursorCores";
 [StructLayout(LayoutKind.Sequential)] struct CURSORICON {public bool icon;public int x,y;public IntPtr mask,color;}
 [StructLayout(LayoutKind.Sequential)] struct CURSORBITMAP {public int type,width,height,stride;public ushort planes,bits;public IntPtr pixels;}
 [DllImport("user32.dll")] static extern IntPtr LoadCursor(IntPtr instance,int id);
 [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr cursor,out CURSORICON info);
 [DllImport("gdi32.dll")] static extern int GetObject(IntPtr obj,int bytes,out CURSORBITMAP bitmap);
 [DllImport("gdi32.dll")] static extern int GetBitmapBits(IntPtr obj,int bytes,byte[] pixels);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("user32.dll")] static extern IntPtr CreateCursor(IntPtr instance,int x,int y,int width,int height,byte[] andMask,byte[] xorMask);
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 static void EnableDpiAwareness(){try{if(!SetProcessDpiAwarenessContext(new IntPtr(-4)))SetProcessDPIAware();}catch{try{SetProcessDPIAware();}catch{}}}
 static bool RunSchtasks(string arguments){
  try{
   var psi=new ProcessStartInfo("schtasks.exe",arguments){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
   using(var p=Process.Start(psi)){if(p==null)return false;p.WaitForExit(5000);return p.HasExited&&p.ExitCode==0;}
  }catch{return false;}
 }
 static bool GuardExists(){try{using(var m=Mutex.OpenExisting(GuardMutex))return true;}catch(WaitHandleCannotBeOpenedException){return false;}}
 static void StartGuard(){
  Directory.CreateDirectory(data);string executable=Path.Combine(data,"Cursor Cores.exe");
  try{using(var run=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)){if(run!=null){run.DeleteValue("CursorCores",false);run.DeleteValue("CursorCoresHalo",false);}}}catch{}
  string cmd="\\\""+executable+"\\\" --guard";
  RunSchtasks("/Create /F /TN \""+GuardTaskName+"\" /TR \""+cmd+"\" /SC ONLOGON /DELAY 0000:01");
  if(!GuardExists()){
   if(!string.Equals(typeof(CursorCores).Assembly.Location,executable,StringComparison.OrdinalIgnoreCase))File.Copy(typeof(CursorCores).Assembly.Location,executable,true);
   using(var process=Process.Start(new ProcessStartInfo(executable,"--guard"){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=data})){}
  }
 }
 static void Log(string message){try{File.AppendAllText(Path.Combine(data,"monitor.log"),DateTime.Now.ToString("s")+" "+message+Environment.NewLine);}catch{}}
 static bool ValidPreferences(string[] v){int color,size,style;return v!=null&&v.Length>=3&&int.TryParse(v[0],out color)&&int.TryParse(v[1],out size)&&size>=16&&size<=128&&int.TryParse(v[2],out style)&&style>=0&&style<PointerStyles.Names.Length;}
 static string[] ReadPreferences(){
  foreach(string name in new string[]{"preferencias.txt","preferencias.bak.txt"})try{string[] v=File.ReadAllLines(Path.Combine(data,name));if(ValidPreferences(v))return v;}catch{}
  using(var k=Registry.CurrentUser.OpenSubKey(@"Software\CursorCores")){if(k!=null){string[] v={Convert.ToString(k.GetValue("Color")),Convert.ToString(k.GetValue("Size")),Convert.ToString(k.GetValue("Style"))};if(ValidPreferences(v))return v;}}
  return null;
 }
 static void SavePreferences(string[] v){
  if(!ValidPreferences(v))throw new InvalidDataException("Preferência inválida.");
  Directory.CreateDirectory(data);string path=Path.Combine(data,"preferencias.txt"),temp=path+".tmp";
  File.WriteAllLines(temp,v);if(File.Exists(path))File.Replace(temp,path,Path.Combine(data,"preferencias.bak.txt"));else File.Move(temp,path);
  File.WriteAllLines(Path.Combine(data,"preferencias.bak.txt"),v);
  using(var k=Registry.CurrentUser.CreateSubKey(@"Software\CursorCores")){k.SetValue("Color",int.Parse(v[0]),RegistryValueKind.DWord);k.SetValue("Size",int.Parse(v[1]),RegistryValueKind.DWord);k.SetValue("Style",int.Parse(v[2]),RegistryValueKind.DWord);}
  Log("Preferência salva: "+v[1]+" px; formato "+v[2]);
 }
 static void ProtectTheme(){
  using(var settings=Registry.CurrentUser.CreateSubKey(@"Software\CursorCores"))using(var theme=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes")){
   if(settings.GetValue("PreviousThemeChangesMousePointers")==null)settings.SetValue("PreviousThemeChangesMousePointers",Convert.ToInt32(theme.GetValue("ThemeChangesMousePointers",1)),RegistryValueKind.DWord);
   theme.SetValue("ThemeChangesMousePointers",0,RegistryValueKind.DWord);
  }
 }
 static void RestoreTheme(){using(var settings=Registry.CurrentUser.OpenSubKey(@"Software\CursorCores"))using(var theme=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes")){if(settings!=null&&settings.GetValue("PreviousThemeChangesMousePointers")!=null)theme.SetValue("ThemeChangesMousePointers",settings.GetValue("PreviousThemeChangesMousePointers"),RegistryValueKind.DWord);}}
 static void ClearAccessibilityCursorOverride(){
  try{
   using(var acc=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Accessibility",true)){
    if(acc!=null&&acc.GetValue("CursorSize")!=null){
     int val=Convert.ToInt32(acc.GetValue("CursorSize"));
     if(val!=1)acc.DeleteValue("CursorSize",false);
    }
   }
  }catch{}
 }
 static void SyncCustomTheme(string folder){
  try{
   string themePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\Windows\Themes\Custom.theme");
   if(!File.Exists(themePath))return;
   string[] lines=File.ReadAllLines(themePath);
   bool inCursors=false,modified=false;
   for(int i=0;i<lines.Length;i++){
    string trimmed=lines[i].Trim();
    if(trimmed.StartsWith("[")&&trimmed.EndsWith("]")){inCursors=string.Equals(trimmed,"[Control Panel\\Cursors]",StringComparison.OrdinalIgnoreCase);continue;}
    if(!inCursors)continue;
    int eq=lines[i].IndexOf('=');
    if(eq<=0)continue;
    string key=lines[i].Substring(0,eq).Trim();
    for(int r=0;r<roles.Length;r++){
     if(string.Equals(key,roles[r],StringComparison.OrdinalIgnoreCase)){
      string target=roles[r]+"="+Path.Combine(folder,files[r]);
      if(!string.Equals(lines[i],target,StringComparison.OrdinalIgnoreCase)){lines[i]=target;modified=true;}
      break;
     }
    }
   }
   if(modified)File.WriteAllLines(themePath,lines);
  }catch{}
 }
 static void StopGuard(){
  try{using(var run=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)){if(run!=null)run.DeleteValue("CursorCores",false);}}catch{}
  RunSchtasks("/Delete /F /TN \""+GuardTaskName+"\"");
  try{using(var signal=EventWaitHandle.OpenExisting(GuardEvent))signal.Set();}catch(WaitHandleCannotBeOpenedException){}
 }
 // A transparent system cursor is temporarily installed by Computer Use.
 // Do not overwrite it or interfere with the tool's overlay/suppression.
 static int CursorWidth(uint id,out bool visible){
  visible=false;CURSORICON info;IntPtr h=LoadCursor(IntPtr.Zero,(int)id);if(h==IntPtr.Zero||!GetIconInfo(h,out info))return 0;
  try{
   if(info.color==IntPtr.Zero){
    CURSORBITMAP mono;if(info.mask==IntPtr.Zero||GetObject(info.mask,Marshal.SizeOf(typeof(CURSORBITMAP)),out mono)==0)return 0;
    if(mono.width<=0||mono.width>1024||mono.height<=0||mono.height>2048)return 0;
    byte[] mask=new byte[mono.stride*mono.height];int count=GetBitmapBits(info.mask,mask.Length,mask),half=mask.Length/2;
    for(int y=0;y<mono.height/2;y++)for(int x=0;x<mono.width;x++){int i=y*mono.stride+x/8,bit=128>>(x%8);if(i+half<count&&((mask[i]&bit)==0||(mask[i+half]&bit)!=0)){visible=true;return mono.width;}}
    return mono.width;
   }
   CURSORBITMAP bitmap;if(GetObject(info.color,Marshal.SizeOf(typeof(CURSORBITMAP)),out bitmap)==0)return 0;
   if(bitmap.width<=0||bitmap.height<=0||bitmap.width>1024||bitmap.height>1024)return 0;
   byte[] pixels=new byte[bitmap.stride*bitmap.height];int read=GetBitmapBits(info.color,pixels.Length,pixels);
   if(bitmap.bits==32){for(int i=3;i<read;i+=4)if(pixels[i]!=0){visible=true;break;}}
   else visible=read>0;
   return bitmap.width;
  }finally{if(info.mask!=IntPtr.Zero)DeleteObject(info.mask);if(info.color!=IntPtr.Zero)DeleteObject(info.color);}
 }
 static bool toolWasActive;
 static bool CaptureToolActive(){foreach(var process in Process.GetProcessesByName("codex-computer-use")){process.Dispose();return true;}return false;}
 static ulong CursorPixels(IntPtr cursor){
  CURSORICON info;if(cursor==IntPtr.Zero||!GetIconInfo(cursor,out info))return 0;
  try{CURSORBITMAP bitmap;if(info.color==IntPtr.Zero||GetObject(info.color,Marshal.SizeOf(typeof(CURSORBITMAP)),out bitmap)==0)return 0;
   if(bitmap.width<=0||bitmap.width>1024||bitmap.height<=0||bitmap.height>1024)return 0;
   byte[] pixels=new byte[bitmap.stride*bitmap.height];int n=GetBitmapBits(info.color,pixels.Length,pixels);ulong hash=14695981039346656037UL;
   unchecked{for(int i=0;i<n;i++){hash^=pixels[i];hash*=1099511628211UL;}}return hash;
  }finally{if(info.mask!=IntPtr.Zero)DeleteObject(info.mask);if(info.color!=IntPtr.Zero)DeleteObject(info.color);}
 }
 static string lastVerifiedFolder;
 static string lastArrowPath;
 static int lastArrowSize;
 static ulong cachedArrowHash;
 static bool MatchesSavedArrow(string path,int size){
  if(!string.Equals(path,lastArrowPath,StringComparison.OrdinalIgnoreCase)||size!=lastArrowSize||cachedArrowHash==0){
   IntPtr expected=LoadImage(IntPtr.Zero,path,2,size,size,0x10);if(expected==IntPtr.Zero)return false;
   try{cachedArrowHash=CursorPixels(expected);lastArrowPath=path;lastArrowSize=size;}finally{DestroyCursor(expected);}
  }
  return CursorPixels(LoadCursor(IntPtr.Zero,32512))==cachedArrowHash;
 }
 static bool GuardTick(){
  string[] preferences=ReadPreferences();if(preferences==null)return false;
  int size=int.Parse(preferences[1]),style=int.Parse(preferences[2]);Color color=Color.FromArgb(int.Parse(preferences[0]));
  bool active=CaptureToolActive(),captureEnded=toolWasActive&&!active;toolWasActive=active;
  bool visible;int width=CursorWidth(32512,out visible);
  if((!visible||width==0)&&!captureEnded)return false;
  string folder=Path.Combine(data,color.ToArgb().ToString("X8")+"-"+size+"-s"+style+"-v7");
  if(!string.Equals(folder,lastVerifiedFolder,StringComparison.OrdinalIgnoreCase)){
   Directory.CreateDirectory(folder);
   foreach(string file in files)if(!File.Exists(Path.Combine(folder,file)))File.WriteAllBytes(Path.Combine(folder,file),(file=="Pointer.cur"||file=="Link.cur")?PointerStyles.CursorFile(color,size,style):ConvertFile(file,color,size));
   lastVerifiedFolder=folder;
  }
  bool changed=false;
  using(var k=Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors")){
   if(Convert.ToInt32(k.GetValue("CursorBaseSize",0))!=size){k.SetValue("CursorBaseSize",size,RegistryValueKind.DWord);changed=true;}
   for(int i=0;i<roles.Length;i++){string path=Path.Combine(folder,files[i]);if(!string.Equals(k.GetValue(roles[i]) as string,path,StringComparison.OrdinalIgnoreCase)){k.SetValue(roles[i],path,RegistryValueKind.String);changed=true;}}
  }
  if(changed){SyncCustomTheme(folder);ClearAccessibilityCursorOverride();}
  bool handVisible;int handWidth=CursorWidth(32649,out handVisible);
  bool ibeamVisible;int ibeamWidth=CursorWidth(32513,out ibeamVisible);
  bool nsVisible;int nsWidth=CursorWidth(32645,out nsVisible);
  bool sizesOk=width==size&&(!handVisible||handWidth==size)&&(!ibeamVisible||ibeamWidth==size)&&(!nsVisible||nsWidth==size);
  if(!captureEnded&&!changed&&sizesOk&&MatchesSavedArrow(Path.Combine(folder,files[0]),size))return false;
  ApplySize(folder,size);Log("Restaurado: "+size+" px; anterior "+width+" px; registro corrigido="+changed);return true;
 }
 static string SizeLabelShort(int size){
  if(size==24)return "Pequeno (24 px)";
  if(size==32)return "Intermediário (32 px)";
  if(size==40)return "Médio (40 px)";
  if(size==48)return "Grande (48 px)";
  return size+" px";
 }
 static void ApplyQuickSize(int newSize){
  string[] pref=ReadPreferences();
  Color c=Color.Black;int style=12;
  if(pref!=null){c=Color.FromArgb(int.Parse(pref[0]));style=int.Parse(pref[2]);}
  lastVerifiedFolder=null;lastArrowPath=null;cachedArrowHash=0;
  Apply(c,newSize,style);
 }
 static void ForceReapplyNow(){
  string[] pref=ReadPreferences();if(pref==null)return;
  int size=int.Parse(pref[1]),style=int.Parse(pref[2]);Color c=Color.FromArgb(int.Parse(pref[0]));
  string folder=Path.Combine(data,c.ToArgb().ToString("X8")+"-"+size+"-s"+style+"-v7");
  Directory.CreateDirectory(folder);
  foreach(string file in files)if(!File.Exists(Path.Combine(folder,file)))File.WriteAllBytes(Path.Combine(folder,file),(file=="Pointer.cur"||file=="Link.cur")?PointerStyles.CursorFile(c,size,style):ConvertFile(file,c,size));
  using(var k=Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors")){
   k.SetValue("CursorBaseSize",size,RegistryValueKind.DWord);
   for(int i=0;i<roles.Length;i++)k.SetValue(roles[i],Path.Combine(folder,files[i]),RegistryValueKind.String);
  }
  ClearAccessibilityCursorOverride();SyncCustomTheme(folder);ApplySize(folder,size);
  lastVerifiedFolder=folder;lastArrowPath=null;cachedArrowHash=0;
  Log("Reaplicado manualmente: "+size+" px");
 }
 static volatile bool forceGuardCheck=true;
 static void RunGuard(){
  bool created;using(var mutex=new Mutex(true,GuardMutex,out created)){
   if(!created)return;
   SessionSwitchEventHandler onSessionSwitch=(s,e)=>{forceGuardCheck=true;};
   EventHandler onDisplayChanged=(s,e)=>{forceGuardCheck=true;};
   UserPreferenceChangedEventHandler onPrefChanged=(s,e)=>{forceGuardCheck=true;};
   SystemEvents.SessionSwitch+=onSessionSwitch;
   SystemEvents.DisplaySettingsChanged+=onDisplayChanged;
   SystemEvents.UserPreferenceChanged+=onPrefChanged;
   try{
    using(var stop=new EventWaitHandle(false,EventResetMode.ManualReset,GuardEvent))
    using(var menu=new ContextMenuStrip())
    using(var tray=new NotifyIcon())
    using(var timer=new System.Windows.Forms.Timer()){
     var openItem=new ToolStripMenuItem("Abrir Cursor Cores...");
     openItem.Font=new Font(openItem.Font,FontStyle.Bold);
     openItem.Click+=(s,e)=>Process.Start(new ProcessStartInfo(Application.ExecutablePath){UseShellExecute=true});
     menu.Items.Add(openItem);
     menu.Items.Add(new ToolStripSeparator());
     string[] sizeLabels={"Pequeno · 24 px","Intermediário · 32 px","Médio · 40 px","Grande · 48 px"};
     var sizeItems=new ToolStripMenuItem[SizeValues.Length];
     Action updateTrayState=()=>{
      string[] p=ReadPreferences();int curSize=p!=null?int.Parse(p[1]):32;
      for(int idx=0;idx<SizeValues.Length;idx++)sizeItems[idx].Checked=(curSize==SizeValues[idx]);
      string tip="Cursor Cores · "+SizeLabelShort(curSize);
      if(tip.Length>63)tip=tip.Substring(0,63);
      tray.Text=tip;
     };
     for(int idx=0;idx<SizeValues.Length;idx++){
      int targetSize=SizeValues[idx];
      var item=new ToolStripMenuItem(sizeLabels[idx]);
      item.Click+=(s,e)=>{try{ApplyQuickSize(targetSize);updateTrayState();}catch(Exception error){Log(error.ToString());}};
      sizeItems[idx]=item;menu.Items.Add(item);
     }
     menu.Items.Add(new ToolStripSeparator());
     var reapplyItem=new ToolStripMenuItem("Reaplicar tamanho agora");
     reapplyItem.Click+=(s,e)=>{try{ForceReapplyNow();updateTrayState();}catch(Exception error){Log(error.ToString());}};
     menu.Items.Add(reapplyItem);
     var haloItem=new ToolStripMenuItem("Mostrar nuvem azul no ponteiro");
     haloItem.Click+=(s,e)=>{try{SetHaloEnabled(!HaloEnabled());haloItem.Checked=HaloEnabled();}catch(Exception error){Log(error.ToString());}};
     menu.Items.Add(haloItem);
     menu.Items.Add(new ToolStripSeparator());
     menu.Items.Add("Encerrar monitor de tamanho",null,(s,e)=>{StopGuard();Application.ExitThread();});
     menu.Opening+=(s,e)=>{updateTrayState();haloItem.Checked=HaloEnabled();};
     tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
     tray.ContextMenuStrip=menu;
     updateTrayState();
     tray.Visible=true;
     tray.DoubleClick+=(s,e)=>Process.Start(new ProcessStartInfo(Application.ExecutablePath){UseShellExecute=true});
     toolWasActive=CaptureToolActive();
     Log("Monitor iniciado");
     int tickNum=0;bool haloChecked=false;forceGuardCheck=true;
     timer.Interval=250;
     timer.Tick+=(s,e)=>{
      if(stop.WaitOne(0)){Application.ExitThread();return;}
      tickNum++;
      if(!haloChecked){haloChecked=true;try{EnsureHaloRunning();}catch(Exception error){Log(error.ToString());}}
      bool shouldCheck=forceGuardCheck||tickNum==1||tickNum==8||tickNum==20||(tickNum%4==0);
      if(shouldCheck){
       forceGuardCheck=false;
       try{if(GuardTick())updateTrayState();}catch(Exception error){Log(error.ToString());}
      }
     };
     timer.Start();Application.Run();tray.Visible=false;
    }
   }finally{
    SystemEvents.SessionSwitch-=onSessionSwitch;
    SystemEvents.DisplaySettingsChanged-=onDisplayChanged;
    SystemEvents.UserPreferenceChanged-=onPrefChanged;
   }
  }
 }
 static void TestPersistence(){
  string previous=data;string temp=Path.Combine(Path.GetTempPath(),"CursorCores-Guard-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
  try{
   data=temp;int count=0;
   foreach(int size in new int[]{24,32,40,48,56,64}){
    File.WriteAllLines(Path.Combine(data,"preferencias.txt"),new[]{Color.Gold.ToArgb().ToString(),size.ToString(),"12"});
    string[] read=ReadPreferences();
    if(read==null||int.Parse(read[1])!=size||int.Parse(read[2])!=12)throw new Exception("Falha nas preferências do monitor: "+size);
    count++;
   }
   if(ValidPreferences(new[]{"0","12","0"})||ValidPreferences(new[]{"0","200","0"}))throw new Exception("Tamanho inválido aceito pelo monitor.");
   File.WriteAllText(Path.Combine(root,"verificacao-persistencia.txt"),count+" tamanhos validados pelo leitor do monitor; inicialização e cursores ativos não alterados.");
  }finally{data=previous;Directory.Delete(temp,true);}
 }
}

partial class CursorCores {
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string HaloRunValue = "CursorCoresHalo";
    private const string SettingsKey = @"Software\CursorCores";
    private const string HaloPrefValue = "HaloEnabled";
    private const string HaloMutexName = @"Local\CursorCoresHalo";

    private static bool HaloEnabled() {
        using (var settings = Registry.CurrentUser.OpenSubKey(SettingsKey)) {
            if (settings != null && settings.GetValue(HaloPrefValue) != null)
                return Convert.ToInt32(settings.GetValue(HaloPrefValue)) != 0;
        }
        bool fromRun = false;
        using (var startup = Registry.CurrentUser.OpenSubKey(RunKey))
            fromRun = startup != null && startup.GetValue(HaloRunValue) is string;
        if (fromRun) {
            try {
                using (var settings = Registry.CurrentUser.CreateSubKey(SettingsKey))
                    settings.SetValue(HaloPrefValue, 1, RegistryValueKind.DWord);
                using (var startup = Registry.CurrentUser.OpenSubKey(RunKey, true))
                    if (startup != null) startup.DeleteValue(HaloRunValue, false);
            } catch { }
        }
        return fromRun;
    }

    private static bool HaloProcessRunning() {
        try { using (var m = Mutex.OpenExisting(HaloMutexName)) return true; }
        catch (WaitHandleCannotBeOpenedException) { return false; }
    }

    private static void EnsureHaloRunning() {
        if (!HaloEnabled() || HaloProcessRunning()) return;
        string executable = Path.Combine(data, "Cursor Cores.exe");
        if (!File.Exists(executable)) executable = Application.ExecutablePath;
        using (var process = Process.Start(new ProcessStartInfo(executable, "--halo") {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(executable)
        })) { }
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
        try {
            using (var startup = Registry.CurrentUser.OpenSubKey(RunKey, true))
                if (startup != null) startup.DeleteValue(HaloRunValue, false);
        } catch { }
        using (var settings = Registry.CurrentUser.CreateSubKey(SettingsKey)) {
            settings.SetValue(HaloPrefValue, enabled ? 1 : 0, RegistryValueKind.DWord);
        }
        if (enabled) {
            EnsureHaloRunning();
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr context);

    private static void RunHalo() {
        SetProcessDpiAwarenessContext(new IntPtr(-4)); // Per-monitor DPI awareness v2.
        using (var mutex = new Mutex(false, @"Local\CursorCoresHalo")) {
            bool acquired;
            try { acquired = mutex.WaitOne(500); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired) return;

            try {
                if (!HaloEnabled()) return;
                using (var halo = new CursorHalo())
                using (var timer = new System.Windows.Forms.Timer { Interval = 16 }) {
                    if (!halo.IsCreated) {
                        Log("Não foi possível criar a nuvem azul do ponteiro.");
                        return;
                    }
                    var preferenceCheck = Stopwatch.StartNew();
                    timer.Tick += (sender, args) => {
                        if (preferenceCheck.ElapsedMilliseconds >= 250) {
                            if (!HaloEnabled()) {
                                Application.ExitThread();
                                return;
                            }
                            halo.EnsureTopMost();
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
    private const uint ExtendedStyle = 0x080800A8; // No activation, layered, tool window, click-through, topmost.
    private const uint PopupStyle = 0x80000000;
    private const uint MoveWithoutActivation = 0x0011; // SWP_NOACTIVATE | SWP_NOSIZE
    private const uint TopMostWithoutMoveOrActivation = 0x0013; // SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE
    private const uint ShowWindowFlag = 0x0040;
    private const uint NoZOrder = 0x0004;
    private const int GwlExStyle = -20;
    private const int WsExTopMost = 0x00000008;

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
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr window, int index);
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

    public void EnsureTopMost() {
        if (window == IntPtr.Zero || !visible) return;
        SetWindowPos(window, new IntPtr(-1), 0, 0, 0, 0, TopMostWithoutMoveOrActivation);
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

        bool lostTopMost = (GetWindowLong(window, GwlExStyle) & WsExTopMost) == 0;
        Point point = info.Position;
        if (visible && !lostTopMost && point.X == lastPosition.X && point.Y == lastPosition.Y) return;
        uint flags = MoveWithoutActivation | (visible ? (lostTopMost ? 0u : NoZOrder) : ShowWindowFlag);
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
