using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Text;
partial class CursorCores : Form {
 [DllImport("user32.dll", SetLastError=true)] static extern bool SystemParametersInfo(uint a,uint b,IntPtr c,uint d);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadCursorFromFile(string p);
 [DllImport("user32.dll")] static extern bool DestroyCursor(IntPtr p);
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr LoadImage(IntPtr h,string name,uint type,int x,int y,uint flags);
 [DllImport("user32.dll",SetLastError=true)] static extern bool SetSystemCursor(IntPtr h,uint id);
 static uint[] cursorIds={32512,32651,32650,32514,32515,32513,32631,32648,32645,32644,32642,32643,32646,32516,32649,32671,32672};
 static void ApplySize(string dest,int size){for(int i=0;i<roles.Length;i++){IntPtr h=LoadImage(IntPtr.Zero,Path.Combine(dest,files[i]),2,size,size,0x10);if(h==IntPtr.Zero)throw new Exception("Não foi possível carregar "+files[i]);if(!SetSystemCursor(h,cursorIds[i])){DestroyCursor(h);if(i<15&&i!=6)throw new Exception("Não foi possível aplicar o tamanho em "+roles[i]);}}}
 static readonly int[] SizeValues={24,32,40,48};
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CursorCores");
 static string[] roles={"Arrow","Help","AppStarting","Wait","Crosshair","IBeam","NWPen","No","SizeNS","SizeWE","SizeNWSE","SizeNESW","SizeAll","UpArrow","Hand","Pin","Person"};
 static string[] files={"Pointer.cur","Help.cur","Work.ani","Busy.ani","Cross.cur","Text.cur","Handwriting.cur","Unavailable.cur","Vert.cur","Horz.cur","Dgn1.cur","Dgn2.cur","Move.cur","Alternate.cur","Link.cur","Pin.cur","Person.cur"};
 int customSize=36;
 int SelectedSize(){return sizes.SelectedIndex<SizeValues.Length?SizeValues[sizes.SelectedIndex]:customSize;}
 ComboBox colors=new ComboBox(), sizes=new ComboBox(), styles=new ComboBox(); Panel preview=new Panel(); Label status=new Label(); Color chosen=Color.FromArgb(155,89,255);
 static string[] labels={"Roxo","Azul","Ciano","Verde","Amarelo","Laranja","Vermelho","Rosa","Branco","Preto","Outra cor..."};
 static Color[] palette={Color.FromArgb(155,89,255),Color.RoyalBlue,Color.Turquoise,Color.LimeGreen,Color.Gold,Color.DarkOrange,Color.Crimson,Color.HotPink,Color.White,Color.Black};
 CursorCores(){
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  Text="Cursor Cores · v2.0"; ClientSize=new Size(430,453); FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false; StartPosition=FormStartPosition.CenterScreen; Font=new Font("Segoe UI",10); BackColor=Color.FromArgb(245,246,250);
  Controls.Add(new Label{Text="Seu cursor, do seu jeito",Location=new Point(24,20),Size=new Size(380,32),Font=new Font("Segoe UI",17,FontStyle.Bold)});
  Controls.Add(new Label{Text="Cor",Location=new Point(24,75),AutoSize=true}); colors.SetBounds(24,100,220,30);colors.DropDownStyle=ComboBoxStyle.DropDownList;colors.Items.AddRange(labels);Controls.Add(colors);
  Controls.Add(new Label{Text="Tamanho",Location=new Point(24,145),AutoSize=true});sizes.SetBounds(24,170,220,30);sizes.DropDownStyle=ComboBoxStyle.DropDownList;sizes.Items.AddRange(new object[]{"Pequeno · 24 px","Intermediário · 32 px (Windows padrão)","Médio · 40 px","Grande · 48 px"});sizes.SelectedIndex=1;Controls.Add(sizes);
  Controls.Add(new Label{Text="Formato",Location=new Point(24,215),AutoSize=true});styles.SetBounds(24,240,220,30);styles.DropDownStyle=ComboBoxStyle.DropDownList;styles.Items.AddRange(PointerStyles.Names);styles.SelectedIndex=0;styles.SelectedIndexChanged+=(s,e)=>{if(styles.SelectedIndex==12){colors.SelectedIndex=9;chosen=Color.Black;}preview.Invalidate();};Controls.Add(styles);
  preview.SetBounds(270,100,130,170);preview.BackColor=Color.FromArgb(225,228,235);preview.Paint+=(s,e)=>{int z=SelectedSize(),c=PointerStyles.ContentSize(styles.SelectedIndex,z);using(var bm=PointerStyles.Render(chosen,z,styles.SelectedIndex)){e.Graphics.DrawImageUnscaled(bm,(preview.Width-c)/2,(preview.Height-c)/2);}};Controls.Add(preview);
  colors.SelectedIndexChanged+=(s,e)=>{if(colors.SelectedIndex<palette.Length)chosen=palette[colors.SelectedIndex];else using(var d=new ColorDialog{Color=chosen,FullOpen=true}){if(d.ShowDialog()==DialogResult.OK)chosen=d.Color;}preview.Invalidate();};colors.SelectedIndex=0;sizes.SelectedIndexChanged+=(s,e)=>{preview.Invalidate();status.Text="Prévia: "+sizes.Text+". Clique em Aplicar e salvar.";};
  AddHaloOption();
  var apply=new Button{Text="Aplicar e salvar",Location=new Point(24,343),Size=new Size(175,38)};apply.Click+=(s,e)=>Run(()=>Apply(chosen,SelectedSize(),styles.SelectedIndex));Controls.Add(apply);
  var restore=new Button{Text="Restaurar anterior",Location=new Point(215,343),Size=new Size(185,38)};restore.Click+=(s,e)=>Run(Restore);Controls.Add(restore);status.SetBounds(24,398,380,45);status.Text="Escolha formato, cor e tamanho e clique em Aplicar.";Controls.Add(status);LoadPreferences();ShowSavedStatus();
 }
 void ShowSavedStatus(){
  string[] saved=ReadPreferences();if(saved==null){status.Text="Escolha o tamanho e clique em Aplicar e salvar.";return;}
  int i=Array.IndexOf(SizeValues,int.Parse(saved[1]));string name=i==0?"Pequeno":i==1?"Intermediário (Windows)":i==2?"Médio":i==3?"Grande":saved[1]+" px";
  status.Text="Salvo para o próximo login: "+name+".";
 }
 void Run(Action a){UseWaitCursor=true;try{a();ShowSavedStatus();}catch(Exception e){MessageBox.Show(e.Message,"Cursor Cores",MessageBoxButtons.OK,MessageBoxIcon.Error);}finally{UseWaitCursor=false;}}
 static byte[] CursorImage(byte[] src,Color color,int size){
  byte[] small=CursorImageRaw(src,color,(int)Math.Round(size*0.85));
  using(var input=new MemoryStream(small,22,small.Length-22))using(var image=Image.FromStream(input))using(var canvas=new Bitmap(size,size,PixelFormat.Format32bppArgb)){
   using(var g=Graphics.FromImage(canvas))g.DrawImageUnscaled(image,0,0);
   using(var png=new MemoryStream()){canvas.Save(png,ImageFormat.Png);byte[] bytes=png.ToArray();using(var output=new MemoryStream())using(var w=new BinaryWriter(output)){w.Write((ushort)0);w.Write((ushort)2);w.Write((ushort)1);w.Write((byte)size);w.Write((byte)size);w.Write((ushort)0);w.Write(BitConverter.ToUInt16(small,10));w.Write(BitConverter.ToUInt16(small,12));w.Write(bytes.Length);w.Write(22);w.Write(bytes);return output.ToArray();}}
  }
 }
 static byte[] CursorImageRaw(byte[] src,Color color,int size){
  int count=BitConverter.ToUInt16(src,4), best=0,dist=int.MaxValue;for(int i=0;i<count;i++){int w=src[6+i*16];if(w==0)w=256;int dd=Math.Abs(w-size);if(dd<dist){dist=dd;best=i;}}
  int entry=6+best*16,len=BitConverter.ToInt32(src,entry+8),off=BitConverter.ToInt32(src,entry+12);int oldWidth=src[entry]==0?256:src[entry],oldHeight=src[entry+1]==0?256:src[entry+1];
  using(var ms=new MemoryStream(src,off,len))using(var im=Image.FromStream(ms))using(var bm=new Bitmap(size,size,PixelFormat.Format32bppArgb)){
   using(var g=Graphics.FromImage(bm)){g.DrawImage(im,0,0,size,size);}for(int y=0;y<size;y++)for(int x=0;x<size;x++){var p=bm.GetPixel(x,y);if(p.A>0&&p.R-p.B>25&&p.G-p.B>15){float shade=Math.Max(p.R,p.G)/255f;bm.SetPixel(x,y,Color.FromArgb(p.A,(int)(color.R*shade),(int)(color.G*shade),(int)(color.B*shade)));}}
   using(var png=new MemoryStream()){bm.Save(png,ImageFormat.Png);byte[] bytes=png.ToArray();using(var output=new MemoryStream())using(var w=new BinaryWriter(output)){w.Write((ushort)0);w.Write((ushort)2);w.Write((ushort)1);w.Write((byte)size);w.Write((byte)size);w.Write((ushort)0);w.Write((ushort)(BitConverter.ToUInt16(src,entry+4)*size/oldWidth));w.Write((ushort)(BitConverter.ToUInt16(src,entry+6)*size/oldHeight));w.Write(bytes.Length);w.Write(22);w.Write(bytes);return output.ToArray();}}
  }
 }
 static byte[] Chunks(byte[] src,int start,int end,Color c,int size){using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){for(int p=start;p+8<=end;){string id=Encoding.ASCII.GetString(src,p,4);int n=BitConverter.ToInt32(src,p+4);if(n<0||p+8+n>end)throw new InvalidDataException("Animação inválida.");byte[] payload;if(id=="icon"){byte[] cur=new byte[n];Array.Copy(src,p+8,cur,0,n);payload=CursorImage(cur,c,size);}else if(id=="LIST"){byte[] sub=Chunks(src,p+12,p+8+n,c,size);payload=new byte[4+sub.Length];Array.Copy(src,p+8,payload,0,4);Array.Copy(sub,0,payload,4,sub.Length);}else{payload=new byte[n];Array.Copy(src,p+8,payload,0,n);}w.Write(Encoding.ASCII.GetBytes(id));w.Write(payload.Length);w.Write(payload);if(payload.Length%2!=0)w.Write((byte)0);p+=8+n+(n%2);}return m.ToArray();}}
 static byte[] ConvertFile(string path,Color c,int size){byte[] b;using(var resource=typeof(CursorCores).Assembly.GetManifestResourceStream("Base."+Path.GetFileName(path)))using(var buffer=new MemoryStream()){if(resource==null)throw new FileNotFoundException("Recurso interno ausente: "+Path.GetFileName(path));resource.CopyTo(buffer);b=buffer.ToArray();}if(Path.GetExtension(path)==".cur")return CursorImage(b,c,size);byte[] chunks=Chunks(b,12,b.Length,c,size);using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(chunks.Length+4);w.Write(Encoding.ASCII.GetBytes("ACON"));w.Write(chunks);return m.ToArray();}}
 static void Backup(){Directory.CreateDirectory(data);string backup=Path.Combine(data,"anterior.dat");if(File.Exists(backup))return;using(var k=Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors"))using(var w=new BinaryWriter(File.Create(backup))){foreach(string r in roles){object v=k.GetValue(r,null,RegistryValueOptions.DoNotExpandEnvironmentNames);w.Write(v!=null);w.Write(v as string??"");w.Write(v==null?1:(int)k.GetValueKind(r));}}}
 static void BackupSize(){string p=Path.Combine(data,"tamanho-anterior.txt");if(File.Exists(p))return;using(var k=Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors")){object v=k.GetValue("CursorBaseSize");File.WriteAllText(p,v==null?"ausente":v.ToString());}}
 static void RestoreSize(){string p=Path.Combine(data,"tamanho-anterior.txt");if(!File.Exists(p))return;using(var k=Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors")){string v=File.ReadAllText(p);if(v=="ausente")k.DeleteValue("CursorBaseSize",false);else k.SetValue("CursorBaseSize",int.Parse(v),RegistryValueKind.DWord);}}
 void LoadPreferences(){try{string[] v=ReadPreferences();if(v==null)return;Color c=Color.FromArgb(int.Parse(v[0]));int si=Array.IndexOf(SizeValues,int.Parse(v[1]));int st=int.Parse(v[2]);if(si<0){sizes.Items.Add("Personalizado · "+v[1]+" px");customSize=int.Parse(v[1]);si=sizes.Items.Count-1;}sizes.SelectedIndex=si;if(st>=0&&st<styles.Items.Count)styles.SelectedIndex=st;for(int i=0;i<palette.Length;i++)if(palette[i].ToArgb()==c.ToArgb()){colors.SelectedIndex=i;chosen=c;return;}chosen=c;preview.Invalidate();}catch{}}
 static void Reload(){SystemParametersInfo(0x57,0,IntPtr.Zero,0);}
 static void Apply(Color c,int size,int style){string dest=Path.Combine(data,c.ToArgb().ToString("X8")+"-"+size+"-s"+style+"-v7");Directory.CreateDirectory(dest);foreach(string f in files){string p=Path.Combine(dest,f);File.WriteAllBytes(p,(f=="Pointer.cur"||f=="Link.cur")?PointerStyles.CursorFile(c,size,style):ConvertFile(Path.Combine(root,"Base",f),c,size));IntPtr h=LoadCursorFromFile(p);if(h==IntPtr.Zero)throw new Exception("Falha ao validar "+f);DestroyCursor(h);}Backup();BackupSize();using(var k=Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors")){k.SetValue("CursorBaseSize",size,RegistryValueKind.DWord);for(int i=0;i<roles.Length;i++)k.SetValue(roles[i],Path.Combine(dest,files[i]),RegistryValueKind.String);}ClearAccessibilityCursorOverride();SyncCustomTheme(dest);ApplySize(dest,size);SavePreferences(new string[]{c.ToArgb().ToString(),size.ToString(),style.ToString()});ProtectTheme();StartGuard();}
 static void Restore(){StopGuard();RestoreTheme();string p=Path.Combine(data,"anterior.dat");if(!File.Exists(p))throw new Exception("Nenhuma alteração foi aplicada por este aplicativo ainda.");using(var k=Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))using(var r=new BinaryReader(File.OpenRead(p))){foreach(string role in roles){bool exists=r.ReadBoolean();string v=r.ReadString();var kind=(RegistryValueKind)r.ReadInt32();if(exists)k.SetValue(role,v,kind);else k.DeleteValue(role,false);}}RestoreSize();Reload();}
 [STAThread] static void Main(string[] args){EnableDpiAwareness();if(args.Length>0&&args[0]=="--halo"){RunHalo();return;}Application.EnableVisualStyles();if(args.Length>0&&args[0]=="--guard"){RunGuard();return;}if(args.Length>0&&args[0]=="--stop-guard"){StopGuard();return;}if(args.Length>0&&args[0]=="--test-persistence"){TestPersistence();return;}if(args.Length>0&&args[0]=="--verify"){Directory.CreateDirectory(Path.Combine(root,"Verificacao"));int total=0;foreach(int size in SizeValues)foreach(string f in files){string p=Path.Combine(root,"Verificacao",size+"-"+f);File.WriteAllBytes(p,ConvertFile(Path.Combine(root,"Base",f),palette[0],size));IntPtr h=LoadCursorFromFile(p);if(h==IntPtr.Zero)throw new Exception("Inválido: "+p);DestroyCursor(h);total++;}File.WriteAllText(Path.Combine(root,"verificacao.txt"),total+" cursores roxos validados pelo Windows; registro não alterado.");return;}bool created;using(var ui=new System.Threading.Mutex(true,"Local\\CursorCoresWindowV2",out created)){if(!created)return;Application.Run(new CursorCores());}}
}
