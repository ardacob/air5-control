using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Foundation;
using Windows.Storage.Streams;

[assembly: System.Reflection.AssemblyVersion("2.2.1.0")]
[assembly: System.Reflection.AssemblyProduct("Air5 Control")]
namespace Air5Control {
 public static class Startup {
  const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
  const string SettingsKey=@"Software\Air5Control";
  public static string Command(string path) {
   if(String.IsNullOrWhiteSpace(path) || path.Contains("\"")) throw new ArgumentException("Invalid executable path");
   return "\""+path+"\" --tray";
  }
  public static bool Preferred() {
   using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(SettingsKey)) return key==null || Convert.ToInt32(key.GetValue("StartupEnabled",1))!=0;
  }
  public static void Set(bool enabled) {
   using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)) {
    if(enabled) key.SetValue("Air5Control",Command(System.Reflection.Assembly.GetExecutingAssembly().Location));
    else key.DeleteValue("Air5Control",false);
   }
   using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(SettingsKey)) key.SetValue("StartupEnabled",enabled?1:0,Microsoft.Win32.RegistryValueKind.DWord);
  }
 }
 public sealed class ReconnectSchedule {
  public DateTime NextAttempt { get; private set; }
  public bool Due(DateTime now) { return now>=NextAttempt; }
  public void Failed(DateTime now) { NextAttempt=now.AddSeconds(15); }
  public void Connected() { NextAttempt=DateTime.MinValue; }
 }
 public sealed class Earbuds : IDisposable {
  BluetoothLEDevice device; GattDeviceService service; GattCharacteristic tx, rx;
  readonly ConcurrentQueue<byte[]> packets = new ConcurrentQueue<byte[]>();
  bool handlerAttached, connectionHandlerAttached, ready; volatile bool disconnected;
  public bool Ready { get { return ready && !disconnected; } private set { ready=value; if(value) disconnected=false; } }
  void OnConnectionStatus(BluetoothLEDevice sender,object args) { try { if(Object.ReferenceEquals(device,sender) && sender.ConnectionStatus==BluetoothConnectionStatus.Disconnected) disconnected=true; } catch {} }
  static readonly Guid ServiceId = new Guid("00001100-d102-11e1-9b23-00025b00a5a5");
  public static byte[] GetPacket(int code) {
   if(code!=6 && code!=7 && code!=9 && code!=14 && code!=16 && code!=35) throw new ArgumentException("GET not allowed");
   return new byte[]{0,10,3,(byte)code};
  }
  public static byte[] ModePacket(int mode) {
   if(mode<0 || mode>2) throw new ArgumentException("Mode not allowed");
   return new byte[]{0,10,3,17,(byte)mode};
  }
  public static void Validate(byte[] p) {
   if(p==null || p.Length<4 || p[0]!=0 || p[1]!=10 || p[2]!=3) throw new ArgumentException("Packet blocked");
   if(p.Length==4 && (p[3]==6 || p[3]==7 || p[3]==9 || p[3]==14 || p[3]==16 || p[3]==35)) return;
   if(p.Length==5 && p[3]==17 && p[4]<=2) return;
   if(p.Length==5 && p[3]==15 && p[4]<=1) return;
   throw new ArgumentException("Packet blocked");
  }
  public static bool Matches(byte[] p,int code) { return p!=null && p.Length>=5 && p[0]==0 && p[1]==10 && p[2]==131 && p[3]==code; }
  public static int? Scalar(byte[] p,int code,int max) {
   return Matches(p,code) && p.Length==6 && p[4]==0 && p[5]<=max ? (int?)p[5] : null;
  }
  static async Task<T> Wait<T>(IAsyncOperation<T> operation) {
   var until=DateTime.UtcNow.AddSeconds(12);
   while(operation.Status==AsyncStatus.Started) { if(DateTime.UtcNow>until) { try { operation.Cancel(); } catch {} throw new TimeoutException("Bluetooth işlemi zaman aşımına uğradı."); } await Task.Delay(40); }
   return operation.GetResults();
  }
  public async Task Connect() {
   Dispose();
   var devices=await Wait(DeviceInformation.FindAllAsync(BluetoothLEDevice.GetDeviceSelector()));
   DeviceInformation target=null;
   foreach(var d in devices) if(String.Equals(d.Name,"SOUNDPEATS Air5 Pro",StringComparison.OrdinalIgnoreCase)) { if(target!=null) throw new Exception("Birden fazla Air5 Pro bulundu."); target=d; }
   if(target==null) throw new Exception("Air5 Pro bulunamadı. Önce Windows Bluetooth ayarlarından eşleştir.");
   device=await Wait(BluetoothLEDevice.FromIdAsync(target.Id));
   if(device==null) throw new Exception("Bluetooth erişimi alınamadı. Kulaklığı yeniden bağlayıp tekrar dene.");
   var services=await Wait(device.GetGattServicesForUuidAsync(ServiceId,BluetoothCacheMode.Uncached));
   if(services.Status!=GattCommunicationStatus.Success || services.Services.Count!=1) throw new Exception("Kontrol servisine ulaşılamadı. PeatsAudio'yu kapatıp tekrar dene.");
   service=services.Services[0];
   var chars=await Wait(service.GetCharacteristicsAsync(BluetoothCacheMode.Uncached));
   if(chars.Status!=GattCommunicationStatus.Success) throw new Exception("Bluetooth kanalları okunamadı.");
   foreach(var c in chars.Characteristics) {
    if(c.Uuid==new Guid("00001101-d102-11e1-9b23-00025b00a5a5")) tx=c;
    if(c.Uuid==new Guid("00001102-d102-11e1-9b23-00025b00a5a5")) rx=c;
   }
   if(tx==null || rx==null) throw new Exception("Kontrol kanalları eksik.");
   rx.ValueChanged+=OnValue; handlerAttached=true;
   var status=await Wait(rx.WriteClientCharacteristicConfigurationDescriptorAsync(GattClientCharacteristicConfigurationDescriptorValue.Notify));
   if(status!=GattCommunicationStatus.Success) throw new Exception("Bildirim bağlantısı kurulamadı.");
   await Task.Delay(700); Ready=true;
   device.ConnectionStatusChanged+=OnConnectionStatus; connectionHandlerAttached=true;
   if(device.ConnectionStatus==BluetoothConnectionStatus.Disconnected) { disconnected=true; throw new Exception("Kulaklık bağlantısı kesildi."); }
  }
  void OnValue(GattCharacteristic sender,GattValueChangedEventArgs args) {
   try { using(var reader=DataReader.FromBuffer(args.CharacteristicValue)) { var b=new byte[reader.UnconsumedBufferLength]; reader.ReadBytes(b); packets.Enqueue(b); } } catch {}
  }
  void Drain() { byte[] b; while(packets.TryDequeue(out b)) {} }
  async Task Send(byte[] p) {
   Validate(p); if(!Ready) throw new Exception("Önce kulaklığa bağlan.");
   GattCommunicationStatus status;
   using(var writer=new DataWriter()) { writer.WriteBytes(p); status=await Wait(tx.WriteValueAsync(writer.DetachBuffer(),GattWriteOption.WriteWithResponse)); }
   if(status!=GattCommunicationStatus.Success) throw new Exception("Bluetooth gönderimi başarısız: "+status);
  }
  public async Task<byte[]> Query(int code) {
   for(int i=0;i<2;i++) {
    Drain(); await Send(GetPacket(code)); var until=DateTime.UtcNow.AddMilliseconds(1800);
    while(DateTime.UtcNow<until) {
     byte[] p; while(packets.TryDequeue(out p)) if(Matches(p,code)) return p;
     await Task.Delay(60);
    }
   }
   return null;
  }
  // A mode change can be audible before the device starts reporting the new value.
  // Issue a single write and poll only the corresponding status characteristic.
  public static async Task<int?> VerifySetting(int target,Func<Task<int?>> read,Func<int,Task> delay,Action<int,int?> observe) {
   int? actual=null;
   int attempt=0;
   foreach(int wait in new[]{450,650,900,1400}) {
    await delay(wait);
    actual=await read();
    observe(++attempt,actual);
    // Query already retries a missing response.
    if(actual==target || !actual.HasValue) break;
   }
   return actual;
  }
  public async Task<int?> SetMode(int mode,Action<int,int?> observe) {
   Drain(); await Send(ModePacket(mode));
   return await VerifySetting(mode,async delegate { return Scalar(await Query(16),16,2); },Task.Delay,observe);
  }
  public static byte[] GamePacket(int state) {
   if(state!=0 && state!=1) throw new ArgumentException("Game state not allowed");
   return new byte[]{0,10,3,15,(byte)state};
  }
  public async Task<int?> SetGame(int state,Action<int,int?> observe) {
   Drain(); await Send(GamePacket(state));
   return await VerifySetting(state,async delegate { return Scalar(await Query(14),14,1); },Task.Delay,observe);
  }
  public void Dispose() {
   Ready=false;
   if(device!=null && connectionHandlerAttached) { try { device.ConnectionStatusChanged-=OnConnectionStatus; } catch {} }
   connectionHandlerAttached=false;
   if(rx!=null && handlerAttached) { try { rx.ValueChanged-=OnValue; } catch {} }
   handlerAttached=false; tx=null; rx=null;
   if(service!=null) { try { service.Dispose(); } catch {} service=null; }
   if(device!=null) { try { device.Dispose(); } catch {} device=null; }
   Drain();
  }
 }

 public sealed class Controller {
  readonly Window window; readonly Earbuds buds=new Earbuds(); readonly DispatcherTimer timer=new DispatcherTimer();
  bool busy, closing, exitRequested; DateTime lastRead=DateTime.MinValue;
  readonly ReconnectSchedule reconnect=new ReconnectSchedule();
  readonly AudioGate audioGate=new AudioGate();
  AudioSnapshot audio=new AudioSnapshot(); string lastAudioLog; bool audioStable; int? game;
  AudioSnapshot ProbeAudio() { return testMode?new AudioSnapshot():AudioOutput.Read(); }
  bool CheckAudio() {
   audio=ProbeAudio(); audioStable=audioGate.Observe(audio,DateTime.UtcNow);
   Text("AudioText",audio.Ready?"Ses çıkışı hazır":"Ses çıkışı bekleniyor");
   Find<TextBlock>("AudioText").ToolTip=audio.Detail;
   string info=(audio.Ready?"READY | ":"WAIT | ")+audio.Detail;
   if(info!=lastAudioLog) { ConnectionLog(audio.Ready?"AUDIO_READY":"WAIT_AUDIO",audio.Detail); lastAudioLog=info; }
   if(!audio.Ready) {
    audioGate.Reset(); LostConnection("Windows ses çıkışı hazır değil; BLE bırakılıyor"); buds.Dispose(); ResetValues();
    Status("Kontrol çevrimdışı",false); Message("Air5 Pro'yu Windows'a bağla. Ses hazır olunca kontroller açılacak.");
   }
   return audio.Ready;
  }
  void Game(int? state) {
   game=state; Text("GameText",state==1?"Açık":state==0?"Kapalı":"—");
   var button=Find<Button>("GameButton");
   button.ToolTip=state==1?"Oyun modunu kapat":state==0?"Oyun modunu aç":"Oyun modu bilgisi alınamadı";
   System.Windows.Automation.AutomationProperties.SetName(button,(string)button.ToolTip);
   Find<Border>("Switch").SetResourceReference(Border.BackgroundProperty,state==1?"Accent":"SwitchOff");
   var thumb=Find<System.Windows.Shapes.Ellipse>("Thumb");
   thumb.HorizontalAlignment=state==1?HorizontalAlignment.Right:state==0?HorizontalAlignment.Left:HorizontalAlignment.Center;
   thumb.Visibility=state.HasValue?Visibility.Visible:Visibility.Hidden;
   if(trayGame!=null) { trayGame.Checked=state==1; trayGame.Text=state==1?"Oyun modu: Açık":state==0?"Oyun modu: Kapalı":"Oyun modu: Durum bilinmiyor"; }
   Enable();
  }
  Action<int,int?> ObserveSetting(string name,int target) {
   return delegate(int attempt,int? value) {
    ConnectionLog(name+"_READ","İstenen="+target+"; Okuma="+attempt+"; Okunan="+(value.HasValue?value.ToString():"Yanıt yok"));
   };
  }
  async Task ChangeGame() {
   if(!CheckAudio() || !buds.Ready || !game.HasValue) return;
   int target=game==1?0:1; Message("Oyun modu değiştiriliyor…");
   int? actual=await buds.SetGame(target,ObserveSetting("GAME",target)); if(!CheckAudio()) return; Game(actual);
   ConnectionLog("GAME_SET","İstenen="+target+"; Okunan="+(actual.HasValue?actual.ToString():"Yanıt yok"));
   Message(actual==target?"Oyun modu güncellendi.":"Oyun modu değişikliği doğrulanamadı.");
  }
  string lastFailure;
  bool connectionConfirmed; int connectionAttempts;
  void ConnectionLog(string kind,string detail) {
   if(testMode) return;
   try {
    string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"connection.log");
    if(File.Exists(path) && new FileInfo(path).Length>262144) File.Copy(path,path+".previous",true);
    if(File.Exists(path) && new FileInfo(path).Length>262144) File.WriteAllText(path,"");
    File.AppendAllText(path,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+" | "+kind+" | "+detail.Replace('\r',' ').Replace('\n',' ')+Environment.NewLine);
   } catch {}
  }
  void LostConnection(string reason) {
   if(connectionConfirmed) {
    ConnectionLog("DISCONNECTED",reason); audioGate.Reset(); audioStable=false; reconnect.Failed(DateTime.UtcNow);
   }
   connectionConfirmed=false;
  }
  Forms.NotifyIcon tray; Forms.ContextMenuStrip trayMenu;
  Forms.ToolStripMenuItem trayStatus, trayAudio, trayLeft, trayRight, trayCase, trayRefresh, trayConnect, trayStartup, trayGame;
  readonly bool testMode, demo;
  bool ControlsReady { get { return demo ? demoConnected : buds.Ready; } }
  bool demoConnected, demoLow;
  readonly Forms.ToolStripMenuItem[] trayModes=new Forms.ToolStripMenuItem[3];
  System.Drawing.Icon trayIcon;
  readonly DispatcherTimer updateTimer=new DispatcherTimer();
  Forms.ToolStripMenuItem checkUpdate, updateStatus, installUpdate;
  readonly Forms.ToolStripMenuItem[] policies=new Forms.ToolStripMenuItem[3];
  Updates.Policy policy=Updates.Policy.Notify;
  bool checking, showInstalledNotes;
  Version available, notified;
  string newNotes;
  const string InstalledNotes="• Tepsi simgesinin üzerine geldiğinde pil değerlerinin yanında bekleyen sürümü de görebilirsin.\n\n• Ayarlar ekranı, yalnızca elle denetleme seçildiğinde neden bildirim gelmediğini açıklar.\n\n• Bildirime tıklayınca sürüm notları açılır. Bildir, ben kurayım seçeneğinde kurulum için Şimdi güncelle düğmesine bas.";
  void SettingsPage(bool visible) {
   Find<Grid>("HomePanel").Visibility=Find<Grid>("HomeFooter").Visibility=visible?Visibility.Collapsed:Visibility.Visible;
   Find<Grid>("SettingsPage").Visibility=visible?Visibility.Visible:Visibility.Collapsed;
   if(visible) { showInstalledNotes=false; RenderNotes(); Find<Button>("BackButton").Focus(); }
   else Find<Button>("SettingsButton").Focus();
  }
  void RenderNotes() {
   bool has=available!=null, incoming=has && !showInstalledNotes;
   Text("NotesTitle","Sürüm notları · v"+(incoming?available.ToString(3):Updates.Display));
   Text("NotesContent",incoming?newNotes:InstalledNotes);
   Find<ScrollViewer>("NotesScroll").ScrollToTop();
   Find<Button>("SwitchNotes").Visibility=has?Visibility.Visible:Visibility.Collapsed;
   Find<Button>("SwitchNotes").Content=incoming?"Yüklü sürüm":"Yeni sürüm";
   Find<System.Windows.Shapes.Ellipse>("UpdateDot").Visibility=has?Visibility.Visible:Visibility.Collapsed;
   Find<Button>("SettingsButton").ToolTip=has?"Yeni sürüm var · v"+available.ToString(3):"Ayarlar ve güncellemeler";
   Find<Button>("InstallNow").Visibility=has?Visibility.Visible:Visibility.Collapsed;
   Find<Button>("CheckNow").Content=has?"Denetle":"Güncellemeleri denetle";
   installUpdate.Visible=has;
   UpdateTray();
   if(has) installUpdate.Text="Şimdi güncelle · v"+available.ToString(3);
  }
  void RenderPolicy() {
   for(int i=0;i<3;i++) {
    bool chosen=(int)policy==i;
    policies[i].Checked=chosen;
    policies[i].Enabled=!testMode && !checking;
    var b=Find<Button>("Policy"+i);
    b.IsEnabled=(!testMode || demo) && !checking;
    b.SetResourceReference(Button.BackgroundProperty,chosen?"Selected":"Surface");
    b.SetResourceReference(Button.ForegroundProperty,chosen?"SelectedInk":"Ink");
    b.SetResourceReference(Button.BorderBrushProperty,chosen?"SelectedLine":"Outline");
    Find<System.Windows.Shapes.Ellipse>("Selected"+i).Visibility=chosen?Visibility.Visible:Visibility.Collapsed;
    System.Windows.Automation.AutomationProperties.SetItemStatus(b,chosen?"Seçili":"");
   }
   Text("PolicyHint",testMode?"Önizlemede tercihler kaydedilmez.":policy==Updates.Policy.Manual?"Bildirimler kapalı. Yeni sürüm uyarısı için “Bildir, ben kurayım” seçeneğini seç.":"GitHub açılıştan 20 saniye sonra ve ardından 6 saatte bir denetlenir.");
   Find<Button>("CheckNow").IsEnabled=Find<Button>("InstallNow").IsEnabled=checkUpdate.Enabled=installUpdate.Enabled=!testMode && !checking;
  }
  void ChoosePolicy(int i) {
   if(checking || (testMode && !demo)) return;
   var next=(Updates.Policy)i;
   try {
    if(!testMode) Updates.Preference=next;
    policy=next; RenderPolicy(); ScheduleUpdate(TimeSpan.FromSeconds(3));
   } catch(Exception ex) {
    Updates.Log("PREFERENCE "+ex.Message);
    Text("PolicyHint","Tercih kaydedilemedi. Yeniden dene.");
    tray.ShowBalloonTip(5000,"Air5 Control","Güncelleme tercihi kaydedilemedi.",Forms.ToolTipIcon.Warning);
   }
  }
  void UpdateState(string headline,string detail,string status) {
   Text("UpdateHeadline",headline); Text("UpdateDetail",detail);
   updateStatus.Text=status;
  }
  void ShowCurrentVersion(DateTime checkedAt) {
   available=null; newNotes=null; RenderNotes();
   string time=checkedAt.ToString("HH:mm",System.Globalization.CultureInfo.InvariantCulture);
   UpdateState("Uygulaman güncel","Son denetim  ·  "+time,"v"+Updates.Display+" · Güncel · Son denetim "+time);
  }
  void ShowAvailable(Version v,string body,bool installing,bool announce=false) {
   bool changed=available!=v;
   available=v; newNotes=Updates.Notes(body);
   if(changed) showInstalledNotes=false;
   RenderNotes();
   string name="v"+v.ToString(3);
   UpdateState(name+" hazır",installing?"Paket indiriliyor ve doğrulanıyor…":"Kurulumdan sonra Air5 Control yeniden açılacak.",name+" hazır");
   if(announce && !testMode && notified!=v) {
    try {
     tray.ShowBalloonTip(9000,"Air5 Control "+name+" hazır",installing?"Yeni sürüm otomatik kuruluyor.":"Sürüm notlarını görmek için tıkla. Kurulumu sen başlatırsın.",Forms.ToolTipIcon.Info);
     notified=v;
     Updates.Log("NOTIFICATION_REQUESTED "+name);
    }
    catch(Exception ex) { Updates.Log("NOTIFICATION "+ex.Message); }
    Updates.Log("AVAILABLE "+name+" "+policy);
   }
  }
  void InitUpdates() {
   Find<Button>("SettingsButton").Click+=delegate { SettingsPage(Find<Grid>("SettingsPage").Visibility!=Visibility.Visible); };
   Find<Button>("BackButton").Click+=delegate { SettingsPage(false); };
   window.PreviewKeyDown+=delegate(object sender,KeyEventArgs e) {
    if(e.Key==Key.Escape && Find<Grid>("SettingsPage").Visibility==Visibility.Visible) { SettingsPage(false); e.Handled=true; }
   };
   Find<Button>("SwitchNotes").Click+=delegate { showInstalledNotes=!showInstalledNotes; RenderNotes(); };
   Find<Button>("CheckNow").Click+=async delegate { await CheckUpdate(false,null); };
   Find<Button>("InstallNow").Click+=async delegate { if(available!=null) await CheckUpdate(false,available); };
   Text("InstalledVersion","Yüklü sürüm  ·  Air5 Control v"+Updates.Display);
   checkUpdate=new Forms.ToolStripMenuItem("Güncellemeleri denetle");
   installUpdate=new Forms.ToolStripMenuItem("Şimdi güncelle");
   updateStatus=new Forms.ToolStripMenuItem("Air5 Control v"+Updates.Display){Enabled=false};
   trayMenu.Items.Add(new Forms.ToolStripSeparator());
   trayMenu.Items.Add("Ayarlar ve sürüm notları",null,delegate { ShowWindow(); SettingsPage(true); });
   var options=new Forms.ToolStripMenuItem("Güncelleme tercihi");
   string[] labels={"Bildir, ben kurayım","Otomatik kur","Yalnızca elle denetle"};
   for(int i=0;i<3;i++) {
    int n=i;
    policies[i]=new Forms.ToolStripMenuItem(labels[i]);
    policies[i].Click+=delegate { ChoosePolicy(n); };
    Find<Button>("Policy"+i).Click+=delegate { ChoosePolicy(n); };
    options.DropDownItems.Add(policies[i]);
   }
   trayMenu.Items.AddRange(new Forms.ToolStripItem[]{updateStatus,checkUpdate,installUpdate,options,new Forms.ToolStripSeparator()});
   checkUpdate.Click+=async delegate { ShowWindow(); SettingsPage(true); await CheckUpdate(false,null); };
   installUpdate.Click+=async delegate { if(available!=null) await CheckUpdate(false,available); };
   if(!testMode) try { policy=Updates.Preference; } catch(Exception ex) { policy=Updates.Policy.Manual; Updates.Log("PREFERENCE "+ex.Message); }
   RenderNotes(); RenderPolicy();
   UpdateState(testMode?"Önizleme":"Sürüm bilgisi",testMode?"Demo internete bağlanmaz.":"Bu oturumda henüz denetlenmedi.",updateStatus.Text);
   if(testMode) return;
   updateTimer.Tick+=async delegate { updateTimer.Stop(); await CheckUpdate(true,null); };
   bool restored=Updates.Restored(Environment.GetCommandLineArgs().Skip(1).ToArray());
   if(restored) UpdateState("Önceki sürüm geri yüklendi","Kurulum tamamlanamadı. Ayrıntılar update.log dosyasında.","Kurulum tamamlanamadı");
   ScheduleUpdate(restored?TimeSpan.FromHours(6):TimeSpan.FromSeconds(20));
  }
  void ScheduleUpdate(TimeSpan delay) {
   updateTimer.Stop();
   if(policy==Updates.Policy.Manual || closing || exitRequested || testMode) return;
   updateTimer.Interval=delay; updateTimer.Start();
  }
  async Task CheckUpdate(bool scheduled,Version approved) {
   if(testMode || checking || closing || exitRequested || (scheduled && policy==Updates.Policy.Manual)) return;
   checking=true; updateTimer.Stop(); RenderPolicy();
   UpdateState("GitHub denetleniyor…","Kararlı sürüm bilgisi alınıyor.","GitHub denetleniyor…");
   Updates.Log((scheduled?"CHECK_AUTO v":approved!=null?"INSTALL_MANUAL v":"CHECK_MANUAL v")+Updates.Display+" "+policy);
   Updates.Candidate pending=null;
   bool downloading=false;
   try {
    var release=await Task.Run(()=>Updates.Query());
    if(closing || exitRequested) return;
    var version=Updates.ParseTag(release.tag_name);
    if(version<=Updates.Current) {
     ShowCurrentVersion(DateTime.Now); Updates.Log("CURRENT v"+Updates.Display);
     return;
    }
    bool install=Updates.ShouldInstall(policy,scheduled,approved,version);
    ShowAvailable(version,release.body,install,scheduled);
    if(!install) return;
    downloading=true;
    pending=await Task.Run(()=>Updates.Prepare(release));
    if(closing || exitRequested || pending==null) return;
    UpdateState("Güncelleme doğrulandı","İşlem bittiğinde uygulama yeniden açılacak.","Kuruluyor…");
    while(busy && !closing && !exitRequested) await Task.Delay(200);
    if(closing || exitRequested) return;
    Updates.Log("APPLY v"+pending.Version.ToString(3));
    Updates.Begin(pending,window.IsVisible);
    pending=null;
    RequestExit();
   } catch(Exception ex) {
    Updates.Log("CHECK_FAILED "+ex.GetType().Name+" "+ex.Message);
    if(!closing && !exitRequested) {
     string message=downloading?"Güncelleme kurulamadı":"GitHub’a ulaşılamadı";
     UpdateState(message,"Tekrar dene. Ayrıntılar update.log dosyasında.",message);
     if(approved!=null || downloading) tray.ShowBalloonTip(7000,"Air5 Control",message,Forms.ToolTipIcon.Warning);
    }
   } finally {
    if(pending!=null) pending.Dispose();
    checking=false;
    if(!closing && !exitRequested) { RenderPolicy(); ScheduleUpdate(TimeSpan.FromHours(6)); }
   }
  }
  void InitTray() {
   trayMenu=new Forms.ContextMenuStrip();
   trayMenu.Items.Add("Air5 Control'ü aç",null,delegate { ShowWindow(); });
   trayMenu.Items.Add(new Forms.ToolStripSeparator());
   trayStatus=new Forms.ToolStripMenuItem("Bağlantı bekleniyor"){Enabled=false}; trayMenu.Items.Add(trayStatus);
   trayAudio=new Forms.ToolStripMenuItem("Ses çıkışı bekleniyor"){Enabled=false}; trayMenu.Items.Add(trayAudio);
   trayLeft=new Forms.ToolStripMenuItem(){Enabled=false}; trayRight=new Forms.ToolStripMenuItem(){Enabled=false}; trayCase=new Forms.ToolStripMenuItem(){Enabled=false};
   trayMenu.Items.AddRange(new Forms.ToolStripItem[]{trayLeft,trayRight,trayCase,new Forms.ToolStripSeparator()});
   string[] labels={"Normal","ANC · Gürültü engelleme","Şeffaflık"};
   foreach(int m in new[]{1,2,0}) {
    int mode=m; var item=new Forms.ToolStripMenuItem(labels[m]); trayModes[m]=item;
    item.Click+=async delegate { await Run(delegate { return Change(mode); }); }; trayMenu.Items.Add(item);
   }
   trayMenu.Items.Add(new Forms.ToolStripSeparator());
   trayGame=new Forms.ToolStripMenuItem("Oyun modu: Durum bilinmiyor"); trayGame.Click+=async delegate { await Run(ChangeGame); }; trayMenu.Items.Add(trayGame);
   trayRefresh=new Forms.ToolStripMenuItem("Pil ve durumu yenile"); trayRefresh.Click+=async delegate { await Run(ReadAll); }; trayMenu.Items.Add(trayRefresh);
   trayConnect=new Forms.ToolStripMenuItem("Bağlan / Yeniden bağlan"); trayConnect.Click+=async delegate { await Run(Connect); }; trayMenu.Items.Add(trayConnect);
   trayMenu.Items.Add(new Forms.ToolStripSeparator());
   trayStartup=new Forms.ToolStripMenuItem("Windows ile başlat"){Enabled=!testMode};
   trayStartup.Click+=delegate { try { bool enabled=!trayStartup.Checked; Startup.Set(enabled); trayStartup.Checked=enabled; } catch(Exception ex) { Log(ex); tray.ShowBalloonTip(6000,"Otomatik başlatma ayarlanamadı",ex.Message,Forms.ToolTipIcon.Warning); } };
   trayMenu.Items.Add(trayStartup);
   InitUpdates();
   trayMenu.Items.Add("Çıkış",null,delegate { RequestExit(); });
   trayIcon=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
   tray=new Forms.NotifyIcon(){Icon=trayIcon,ContextMenuStrip=trayMenu,Text="Air5 Control",Visible=!demo};
   tray.BalloonTipClicked+=delegate { if(!closing && available!=null) { ShowWindow(); SettingsPage(true); } };
   tray.DoubleClick+=delegate { ShowWindow(); };
   UpdateTray();
  }
  void UpdateTray() {
   if(tray==null || closing) return;
   trayLeft.Text="Sol kulaklık: "+Find<TextBlock>("LeftValue").Text;
   trayRight.Text="Sağ kulaklık: "+Find<TextBlock>("RightValue").Text;
   trayCase.Text="Şarj kutusu: "+Find<TextBlock>("CaseValue").Text;
   trayStatus.Text=Find<TextBlock>("ConnectionText").Text+" · "+Find<TextBlock>("ModeText").Text;
   trayAudio.Text=Find<TextBlock>("AudioText").Text;
   string tip=(available==null?"Air5 Pro":"v"+available.ToString(3)+" hazır")+" | Sol "+Find<TextBlock>("LeftValue").Text+" | Sağ "+Find<TextBlock>("RightValue").Text+" | Kutu "+Find<TextBlock>("CaseValue").Text;
   tray.Text=tip.Length>63?tip.Substring(0,63):tip;
  }
  void ShowWindow() { window.Opacity=1; window.ShowInTaskbar=true; window.ShowActivated=true; window.WindowState=WindowState.Normal; window.Show(); window.Activate(); }
  void HideWindow() { window.Hide(); }
  void RequestExit() { exitRequested=true; HideWindow(); if(!busy) window.Close(); }
  void Cleanup() { ConnectionLog("EXIT","Uygulama kapatıldı"); closing=true; timer.Stop(); updateTimer.Stop(); buds.Dispose(); tray.Visible=false; tray.Dispose(); trayMenu.Dispose(); if(trayIcon!=null) trayIcon.Dispose(); }
  T Find<T>(string name) where T:class { return window.FindName(name) as T; }
  bool dark;
  static Color Tone(string hex) { return (Color)ColorConverter.ConvertFromString("#"+hex); }
  void Paint(string key,string day,string night) {
   var brush=new SolidColorBrush(Tone(dark?night:day));
   brush.Freeze(); window.Resources[key]=brush;
  }
  void ApplyTheme(bool useDark) {
   dark=useDark;
   Paint("Page","FAF9F6","101113");
   Paint("Ink","222221","F6F6F7");
   Paint("Sub","666460","B1B3BB");
   Paint("Accent","FF602B","FF7848");
   Paint("Edge","D6D3CD","313236");
   Paint("Surface","FFFFFF","1B1C20");
   Paint("Outline","E3E0D9","323439");
   Paint("Track","DCD9D2","444549");
   Paint("DemoInk","A73C12","FF966F");
   Paint("Rule","DAD7D0","38393E");
   Paint("Secondary","575551","CBCBD1");
   Paint("Meter","343331","F0F0F1");
   Paint("Action","EDEBE5","303136");
   Paint("Ring","C8C5BE","686A72");
   Paint("On","248454","6BDD9C");
   Paint("Off","A59E92","94969D");
   Paint("SwitchOff","CAC8C3","51535C");
   Paint("Low","B63912","FF9872");
   Paint("Selected","222321","35241E");
   Paint("SelectedLine","222321","FF8456");
   Paint("SelectedInk","FFFFFF","FFF7F2");
   Paint("SelectedSub","D2D1CB","E7C4B4");
   Paint("Tick","FF6938","FF7947");
   Paint("Hover","0F908070","0FFFFFFF");
   Paint("Focus","EC5F23","FFB38B");
   Paint("Arc1","85FFFFFF","27FFE8D9");
   Paint("Arc2","A3FFFFFF","3EFFD8C6");
   Paint("Arc3","D8FFFFFF","56FFCCB0");
   var cover=new RadialGradientBrush();
   cover.Center=new System.Windows.Point(.5,.46); cover.GradientOrigin=new System.Windows.Point(.5,.46);
   cover.RadiusX=.74; cover.RadiusY=.59;
   cover.GradientStops.Add(new GradientStop(Tone(dark?"573B32":"CFB29F"),0));
   cover.GradientStops.Add(new GradientStop(Tone(dark?"302828":"E8D7C8"),.55));
   cover.GradientStops.Add(new GradientStop(Tone(dark?"1B1C20":"F0EEE8"),1));
   cover.Freeze(); window.Resources["Cover"]=cover;
   var halo=new RadialGradientBrush();
   halo.GradientStops.Add(new GradientStop(Tone(dark?"C5D6855D":"FFF0DF"),0));
   halo.GradientStops.Add(new GradientStop(Tone(dark?"67B26A50":"90D5AA91"),.5));
   halo.GradientStops.Add(new GradientStop(Tone(dark?"00C35828":"00F5C3A2"),1));
   halo.Freeze(); window.Resources["Halo"]=halo;
   var toggle=Find<Button>("ThemeButton");
   toggle.ToolTip=dark?"Açık temaya geç":"Koyu temaya geç";
   System.Windows.Automation.AutomationProperties.SetName(toggle,(string)toggle.ToolTip);
   Find<System.Windows.Shapes.Path>("Sun").Visibility=dark?Visibility.Visible:Visibility.Collapsed;
   Find<System.Windows.Shapes.Path>("Moon").Visibility=dark?Visibility.Collapsed:Visibility.Visible;
  }
  void InitTheme() {
   bool initialDark=true;
   if(!testMode) {
    try { using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Air5Control")) {
     if(key!=null) initialDark=!String.Equals(key.GetValue("Theme") as string,"Light",StringComparison.Ordinal);
    }} catch(Exception ex) { Log(ex); }
   }
   ApplyTheme(initialDark);
   Find<Button>("ThemeButton").Click+=delegate {
    ApplyTheme(!dark);
    if(!testMode) {
     try { using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Air5Control")) key.SetValue("Theme",dark?"Dark":"Light"); }
     catch(Exception ex) { Log(ex); Message("Tema değişti ancak tercih kaydedilemedi."); }
    }
   };
  }
  void Text(string name,string value) { Find<TextBlock>(name).Text=value; }
  void Message(string value) { Text("Message",value); Find<TextBlock>("Message").ToolTip=value; }
  void Status(string value,bool connected) { Find<Button>("ConnectButton").Content=connected?"Yeniden bağlan":"Bağlan"; Text("ConnectionText",value); Find<System.Windows.Shapes.Ellipse>("StatusDot").SetResourceReference(System.Windows.Shapes.Shape.FillProperty,connected?"On":"Off"); UpdateTray(); }
  void Enable() {
   Find<Button>("ConnectButton").IsEnabled=!busy; Find<Button>("RefreshButton").IsEnabled=!busy && ControlsReady;
   foreach(string id in new[]{"AncButton","TransparencyButton","NormalButton"}) Find<Button>(id).IsEnabled=!busy && ControlsReady;
   trayConnect.Enabled=!busy && !exitRequested; trayRefresh.Enabled=!busy && ControlsReady && !exitRequested;
   foreach(var item in trayModes) item.Enabled=!busy && ControlsReady && !exitRequested;
   Find<Button>("GameButton").IsEnabled=!busy && ControlsReady && game.HasValue && !exitRequested;
   trayGame.Enabled=!busy && ControlsReady && game.HasValue && !exitRequested;
  }
  void Battery(string prefix,int? value) {
   Text(prefix+"Value",value.HasValue?value+"%":"—");
   var bar=Find<ProgressBar>(prefix+"Bar");
   bar.Value=value??0;
   bar.SetResourceReference(Control.ForegroundProperty,value<=20?"Low":"Meter");
   Find<TextBlock>(prefix+"Value").SetResourceReference(TextBlock.ForegroundProperty,value<=20?"Low":"Ink");
   Find<TextBlock>(prefix+"Value").ToolTip=value.HasValue?"Kulaklığın bildirdiği pil seviyesi":"Pil bilgisi alınamadı.";
   UpdateTray();
  }
  void Mode(int? mode) {
   Text("ModeText",mode==1?"Gürültü engelleme açık":mode==2?"Şeffaflık açık":mode==0?"Normal mod":"Durum okunamadı");
   string[] ids={"NormalButton","AncButton","TransparencyButton"};
   for(int i=0;i<ids.Length;i++) {
    trayModes[i].Checked=mode.HasValue && mode.Value==i;
    var b=Find<Button>(ids[i]); bool selected=mode.HasValue && mode.Value==i;
    string prefix=ids[i].Replace("Button","");
    b.SetResourceReference(Control.BackgroundProperty,selected?"Selected":"Surface");
    b.SetResourceReference(Control.BorderBrushProperty,selected?"SelectedLine":"Outline");
    b.SetResourceReference(Control.ForegroundProperty,selected?"SelectedInk":"Ink");
    Find<TextBlock>(prefix+"Hint").SetResourceReference(TextBlock.ForegroundProperty,selected?"SelectedSub":"Sub");
    var dot=Find<System.Windows.Shapes.Ellipse>(prefix+"Dot");
    if(selected) dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty,"Tick");
    else dot.Fill=Brushes.Transparent;
    dot.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,selected?"Tick":"Ring");
    Find<System.Windows.Shapes.Path>(prefix+"Tick").Visibility=selected?Visibility.Visible:Visibility.Hidden;
    System.Windows.Automation.AutomationProperties.SetItemStatus(b,selected?"Seçili":"");
   }
   UpdateTray();
  }
  void ResetValues() { Battery("Left",null); Battery("Right",null); Battery("Case",null); Mode(null); Game(null); Text("Detail","Pil bilgisi bekleniyor"); Text("VersionText","Air5 Control "+Updates.Display); }
  void Log(Exception ex) { if(testMode) return; try { File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"air5.log"),DateTime.Now.ToString("s")+" "+ex+Environment.NewLine); } catch {} }
  async Task Run(Func<Task> action) {
   if(busy || closing || exitRequested) return; busy=true; Enable();
   try { await action(); }
   catch(Exception ex) { LostConnection(ex.Message); ConnectionLog("ERROR",ex.Message); buds.Dispose(); ResetValues(); Status("Kulaklık bekleniyor",false); Message(ex.Message+" Otomatik olarak yeniden denenecek."); if(lastFailure!=ex.Message) Log(ex); lastFailure=ex.Message; }
   finally {
    if(buds.Ready) { reconnect.Connected(); lastFailure=null; } else reconnect.Failed(DateTime.UtcNow);
    busy=false; if(exitRequested && !closing) window.Close(); else if(!closing) Enable();
   }
  }
  async Task Maintain() {
   if(busy || closing || exitRequested) return;
   if(!CheckAudio()) { Enable(); return; }
   if(!buds.Ready) {
    LostConnection("Bluetooth bağlantı durumu kesildi");
    buds.Dispose(); ResetValues(); Status(audioStable?"Kontrol bekleniyor":"Kontrol hazırlanıyor",false);
    if(!audioStable) Message("Ses çıkışı denetleniyor. Ardından kontroller açılacak.");
    else if(!reconnect.Due(DateTime.UtcNow) && lastFailure==null) Message("Kontrol bağlantısı yeniden denenecek.");
    Enable();
    if(audioStable && reconnect.Due(DateTime.UtcNow)) await Run(Connect);
   } else if(DateTime.Now-lastRead>=TimeSpan.FromSeconds(30)) await Run(ReadAll);
  }
  async Task ReadAll() {
   if(!CheckAudio() || !buds.Ready) return;
   var l=Earbuds.Scalar(await buds.Query(6),6,100);
   var r=Earbuds.Scalar(await buds.Query(7),7,100);
   var c=Earbuds.Scalar(await buds.Query(35),35,100);
   var mode=Earbuds.Scalar(await buds.Query(16),16,2);
   var gameReply=await buds.Query(14); Game(Earbuds.Scalar(gameReply,14,1));
   if(!connectionConfirmed) ConnectionLog("GAME_STATE",gameReply==null?"Yanıt yok":BitConverter.ToString(gameReply));
   if(!CheckAudio()) return;
   Battery("Left",l); Battery("Right",r); Battery("Case",c); Mode(mode);
   if(!l.HasValue && !r.HasValue && !mode.HasValue) {
    LostConnection("Pil ve mod sorgularına yanıt alınamadı"); ConnectionLog("NO_RESPONSE","Pil/mod okunamadı; yeniden denenecek"); buds.Dispose(); ResetValues(); Status("Kulaklık bekleniyor",false); Message("Yanıt alınamadı. Otomatik olarak yeniden bağlanılacak."); return;
   }
   Status("Kontrol bağlı",true); lastRead=DateTime.Now;
   Text("Detail","Son güncelleme  "+lastRead.ToString("HH:mm"));
   Find<TextBlock>("CaseValue").ToolTip=c.HasValue?"Kutunun bildirdiği son pil seviyesi":"Kutu pil bilgisi alınamadı.";
  }
  async Task Connect() {
   if(connectionConfirmed && !buds.Ready) LostConnection("Kontrol kanalı kesildi; önce ses bağlantısı yeniden beklenecek");
   if(!CheckAudio()) return;
   if(!audioStable) { Status("Kontrol hazırlanıyor",false); Message("Ses çıkışı hazırlanıyor. Kontroller birkaç saniye içinde açılacak."); return; }
   connectionAttempts++; ConnectionLog("CONNECT_ATTEMPT","Deneme "+connectionAttempts);
   ResetValues(); Status("Bağlanıyor…",false); Message("Air5 Pro ile kontrol bağlantısı kuruluyor…");
   await buds.Connect();
   if(!CheckAudio()) return;
   var fw=await buds.Query(9);
   if(Earbuds.Matches(fw,9) && fw[4]==0 && fw.Length>5) Text("VersionText","v"+Updates.Display+"   ·   "+System.Text.Encoding.ASCII.GetString(fw,5,fw.Length-5).Trim('\0'));
   await ReadAll(); if(buds.Ready) {
    connectionConfirmed=true;
    ConnectionLog("CONNECTED","Deneme "+connectionAttempts+"; Sol="+Find<TextBlock>("LeftValue").Text+"; Sağ="+Find<TextBlock>("RightValue").Text+"; Kutu="+Find<TextBlock>("CaseValue").Text+"; Mod="+Find<TextBlock>("ModeText").Text);
    Message("Air5 Pro kullanıma hazır.");
   }
  }
  async Task Change(int mode) {
   if(!CheckAudio() || !buds.Ready) return;
   Message("Dinleme modu değiştiriliyor…");
   int? actual=await buds.SetMode(mode,ObserveSetting("MODE",mode));
   if(!CheckAudio()) return;
   Mode(actual);
   ConnectionLog("MODE_SET","İstenen="+mode+"; Okunan="+(actual.HasValue?actual.ToString():"Yanıt yok"));
   Message(actual==mode?"Dinleme modu değiştirildi.":"Mod değişikliği doğrulanamadı. Durum yeniden okundu.");
  }
  public Controller(Window w,bool startConnection=true,bool startHidden=false,bool demoMode=false) {
   window=w; testMode=!startConnection; demo=demoMode && testMode;
   using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("Air5Photo")) {
    var photo=new BitmapImage();
    photo.BeginInit();
    photo.CacheOption=BitmapCacheOption.OnLoad;
    photo.StreamSource=stream;
    photo.EndInit();
    photo.Freeze();
    Find<Image>("ProductPhoto").Source=photo;
   }
   ConnectionLog("START","Air5 Control "+Updates.Display+"; önce ses çıkışı, 8 saniye kararlılık, ardından BLE; yeniden deneme 15 saniye");
   if(startHidden) { window.Opacity=0; window.ShowInTaskbar=false; window.ShowActivated=false; }
   InitTheme(); InitTray(); ResetValues(); Enable();
   if(demo) {
    Find<TextBlock>("DemoLabel").Visibility=Visibility.Visible;
    Find<Button>("Minimize").ToolTip="Küçült";
    Find<Button>("Close").ToolTip="Önizlemeyi kapat";
    Find<Button>("ConnectButton").Click+=delegate { Demo(!demoConnected); };
    Find<Button>("RefreshButton").Click+=delegate {
     demoLow=!demoLow;
     Battery("Left",demoLow?15:90); Battery("Right",demoLow?20:85); Battery("Case",demoLow?(int?)null:60);
     Text("Detail","Son güncelleme  "+DateTime.Now.ToString("HH:mm"));
     Message(demoLow?"Düşük pil örneği. Kutu pil bilgisi alınamadı.":"Örnek değerler yenilendi.");
    };
    Find<Button>("AncButton").Click+=delegate { Mode(1); Message("ANC açık."); };
    Find<Button>("TransparencyButton").Click+=delegate { Mode(2); Message("Şeffaflık açık."); };
    Find<Button>("NormalButton").Click+=delegate { Mode(0); Message("Normal mod açık."); };
    Find<Button>("GameButton").Click+=delegate { Game(game==1?0:1); Message(game==1?"Oyun modu açık.":"Oyun modu kapalı."); };
    Demo(true);
   } else {
    if(!testMode) { try { bool enabled=Startup.Preferred(); Startup.Set(enabled); trayStartup.Checked=enabled; } catch(Exception ex) { Log(ex); tray.ShowBalloonTip(6000,"Otomatik başlatma ayarlanamadı",ex.Message,Forms.ToolTipIcon.Warning); } }
    Find<Button>("ConnectButton").Click+=async delegate { await Run(Connect); };
    Find<Button>("RefreshButton").Click+=async delegate { await Run(async delegate { Message("Pil ve mod bilgileri okunuyor…"); await ReadAll(); if(buds.Ready) Message("Bilgiler güncellendi."); }); };
    Find<Button>("AncButton").Click+=async delegate { await Run(delegate { return Change(1); }); };
    Find<Button>("TransparencyButton").Click+=async delegate { await Run(delegate { return Change(2); }); };
    Find<Button>("NormalButton").Click+=async delegate { await Run(delegate { return Change(0); }); };
    Find<Button>("GameButton").Click+=async delegate { await Run(ChangeGame); };
   }
   Find<Button>("Minimize").Click+=delegate { if(demo) window.WindowState=WindowState.Minimized; else HideWindow(); };
   Find<Button>("Close").Click+=delegate { window.Close(); };
   Find<Grid>("TitleDrag").MouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e) { if(e.OriginalSource is TextBlock || e.OriginalSource==Find<Grid>("TitleDrag")) window.DragMove(); };
   window.StateChanged+=delegate { if(!demo && window.WindowState==WindowState.Minimized) HideWindow(); };
   window.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e) { if(!demo && !exitRequested) { e.Cancel=true; HideWindow(); } else Cleanup(); };
   Application.Current.SessionEnding+=delegate { exitRequested=true; };
   bool loaded=false;
   window.Loaded+=async delegate { if(loaded) return; loaded=true; if(startHidden) { HideWindow(); window.Opacity=1; } if(startConnection) await Run(Connect); };
   timer.Interval=TimeSpan.FromSeconds(3);
   timer.Tick+=async delegate { await Maintain(); };
   if(startConnection) timer.Start();
  }
  public void Demo(bool connected) {
   if(!demo) throw new InvalidOperationException();
   demoConnected=connected; demoLow=false;
   if(connected) {
    Text("AudioText","Ses çıkışı hazır"); Status("Kontrol bağlı",true);
    Battery("Left",90); Battery("Right",85); Battery("Case",60);
    Mode(1); Game(1);
    Text("Detail","Son güncelleme  16:42"); Text("VersionText","v"+Updates.Display+"   ·   S1_20250410_V2.2");
    Message("Önizleme açık. Değişiklikler kulaklığa gönderilmez.");
    Find<Button>("ConnectButton").Content="Bağlantıyı kes";
   } else {
    CheckAudio();
    Find<Button>("ConnectButton").Content="Bağlan";
    Message("Örnek bağlantı kesildi. Tekrar denemek için Bağlan'a bas.");
   }
   Enable();
  }
  public void TestTheme(bool expected) {
   var mode=Find<TextBlock>("ModeText").Text;
   var charge=Find<TextBlock>("LeftValue").Text;
   var oldGame=game;
   Find<Button>("ThemeButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   if(dark!=expected || mode!=Find<TextBlock>("ModeText").Text || charge!=Find<TextBlock>("LeftValue").Text || oldGame!=game)
    throw new Exception("Theme state failed");
   if(((SolidColorBrush)window.Background).Color!=Tone(dark?"101113":"FAF9F6")) throw new Exception("Theme background failed");
  }
  public void TestDesign() {
   foreach(var id in new[]{"Normal","Transparency","Anc"}) {
    Find<Button>(id+"Button").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    foreach(var key in new[]{"Normal","Transparency","Anc"}) if((Find<System.Windows.Shapes.Path>(key+"Tick").Visibility==Visibility.Visible)!=(key==id)) throw new Exception("Mode indicator mismatch");
   }
   Find<Button>("GameButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   if(game!=0 || Find<System.Windows.Shapes.Ellipse>("Thumb").HorizontalAlignment!=HorizontalAlignment.Left) throw new Exception("Game switch mismatch");
   Find<Button>("RefreshButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   if(Find<ProgressBar>("LeftBar").Value!=15) throw new Exception("Low battery");
   if(Find<TextBlock>("CaseValue").Text!="—" || Find<ProgressBar>("CaseBar").Value!=0) throw new Exception("Missing case");
   Demo(false);
   if(Find<Button>("AncButton").IsEnabled || Find<Button>("GameButton").IsEnabled || game!=null || Find<TextBlock>("LeftValue").Text!="—") throw new Exception("Disconnected state");
   Demo(true);
  }
  public void PreviewSettings(bool incoming) {
   SettingsPage(true);
   if(incoming) ShowAvailable(new Version(2,2,2,0),"### Örnek sürüm notları\n\n- Bildirimden sürüm notlarına geçebilirsin.\n- Kurulumdan sonra uygulama yeniden açılır.\n- Bu örnekte güncelleme yapılmaz.",false);
   else ShowCurrentVersion(new DateTime(2026,12,16,18,42,0));
  }
  public void FinishPreview() { Cleanup(); }
  public void TestTray() {
   if(Find<TextBlock>("VersionText").Text!="Air5 Control "+Updates.Display || updateStatus.Text!="Air5 Control v"+Updates.Display)
    throw new Exception("Version display mismatch");
   ShowCurrentVersion(new DateTime(2026,12,16,8,5,0));
   if(updateStatus.Text!="v"+Updates.Display+" · Güncel · Son denetim 08:05") throw new Exception("Update time missing");
   if(window.IsVisible || window.ShowInTaskbar || trayStartup.Enabled || policies[0].Enabled || checkUpdate.Enabled || updateTimer.IsEnabled) throw new Exception("Hidden startup failed");
   Find<Button>("SettingsButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   if(Find<Grid>("SettingsPage").Visibility!=Visibility.Visible || !Find<TextBlock>("NotesContent").Text.Contains("Ayarlar") || Find<Button>("InstallNow").Visibility!=Visibility.Collapsed) throw new Exception("Settings page");
   ShowAvailable(new Version(2,2,2,0),"**Yeni özellikler**",false);
   if(Find<Button>("InstallNow").Visibility!=Visibility.Visible || Find<TextBlock>("NotesContent").Text!="Yeni özellikler" || Find<System.Windows.Shapes.Ellipse>("UpdateDot").Visibility!=Visibility.Visible) throw new Exception("Notification badge");
   if(!tray.Text.Contains("v2.2.2 hazır") || !tray.Text.Contains("Kutu")) throw new Exception("Pending update tooltip");
   Find<Button>("SwitchNotes").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   if(Find<TextBlock>("NotesContent").Text!=InstalledNotes) throw new Exception("Installed release notes");
   ShowCurrentVersion(DateTime.Now);
   if(tray.Text.Contains("hazır") || !tray.Text.Contains("Kutu")) throw new Exception("Stale tray update");
   Find<Button>("BackButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   if(Find<Grid>("HomePanel").Visibility!=Visibility.Visible || Find<Button>("InstallNow").Visibility!=Visibility.Collapsed) throw new Exception("Back button");
   Battery("Left",90); Battery("Right",80); Battery("Case",70); Mode(1);
   if(trayLeft.Text!="Sol kulaklık: 90%" || !tray.Text.Contains("Kutu 70%")) throw new Exception("Tray battery display failed");
   foreach(int m in new[]{0,1,2}) { Mode(m); for(int i=0;i<3;i++) if(trayModes[i].Checked!=(i==m)) throw new Exception("Tray mode selection failed"); }
   if(trayRefresh.Enabled || trayModes[0].Enabled || !trayConnect.Enabled) throw new Exception("Disconnected menu state failed");
   window.WindowState=WindowState.Minimized; if(window.IsVisible) throw new Exception("Minimize did not hide");
   ShowWindow(); if(!window.IsVisible || window.WindowState!=WindowState.Normal) throw new Exception("Restore failed");
   window.Close(); if(window.IsVisible || closing) throw new Exception("Close did not hide to tray");
   ShowWindow(); Battery("Case",null); if(!trayCase.Text.Contains("—")) throw new Exception("Unavailable battery display failed");
   reconnect.Failed(DateTime.UtcNow); Maintain().GetAwaiter().GetResult();
   if(Find<TextBlock>("ConnectionText").Text!="Kontrol çevrimdışı" || !window.IsVisible || connectionAttempts!=0) throw new Exception("Audio-first maintenance failed");
   Connect().GetAwaiter().GetResult(); if(connectionAttempts!=0) throw new Exception("Manual connect bypassed audio gate");
   Game(1); if(!trayGame.Checked || Find<System.Windows.Shapes.Ellipse>("Thumb").HorizontalAlignment!=HorizontalAlignment.Right || !Find<Button>("GameButton").ToolTip.ToString().Contains("kapat")) throw new Exception("Game UI failed");
   Game(null); if(trayGame.Enabled || Find<Button>("GameButton").IsEnabled) throw new Exception("Unknown game state enabled");
   audioGate.Observe(new AudioSnapshot(){Ready=true,EndpointId="test"},DateTime.UtcNow.AddSeconds(-10)); audioStable=true; connectionConfirmed=true;
   LostConnection("Simulated loss");
   if(audioStable || reconnect.Due(DateTime.UtcNow)) throw new Exception("Disconnect did not reset audio settling and cooldown");
   bool ran=false; busy=true;
   Run(delegate { ran=true; return Task.FromResult(0); }).GetAwaiter().GetResult(); busy=false;
   if(ran) throw new Exception("Concurrent operation allowed");
   Run(delegate { throw new InvalidOperationException("SIMULATED DISCONNECT TEST"); }).GetAwaiter().GetResult();
   if(closing || !window.IsVisible || reconnect.Due(DateTime.UtcNow) || trayModes[0].Enabled) throw new Exception("Failure recovery failed");
   RequestExit(); if(!closing || tray.Visible || timer.IsEnabled) throw new Exception("Exit cleanup failed");
   File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tray-test.txt"),"PASS: pending version tooltip, settings, badge, notes, manual install visibility, version and update time; hidden startup; tray batteries/modes; audio absent blocks automatic and manual BLE connection; disconnect resets audio settling and cooldown; game labels and unknown-state disabling; concurrent operations blocked; failure retry; restore/close/exit. No Bluetooth operations or startup registry changes.");
  }
 }
 public static class Program {
  [STAThread] public static int Main(string[] args) {
   try {
#if !AIR5_DEMO
    if(args.Length>0 && args[0]=="--apply") return Updates.Apply(args);
    if(args.Length>0 && args[0]=="--check-update") {
     using(var c=Updates.Check(true)) {
      Updates.Log(c==null?"NO_NEWER v"+Updates.Display:"VERIFIED v"+c.Version.ToString(3));
     }
     return 0;
    }
#endif
    if(args.Length>0 && args[0]=="--self-test") { Test(); return 0; }
    if(args.Length>0 && args[0]=="--audio-test") {
     var state=AudioOutput.Read(); File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"audio-test.txt"),"Ready="+state.Ready+Environment.NewLine+"Endpoint="+state.EndpointId+Environment.NewLine+state.Detail+Environment.NewLine+state.Error); return 0;
    }
    var app=new Application();
    #if !AIR5_DEMO
    if(args.Length>0 && args[0]=="--connection-test") { ConnectionTest().GetAwaiter().GetResult(); return 0; }
#endif
    var resource=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("Air5UI");
    Window window; using(var stream=resource) window=(Window)XamlReader.Load(stream);
    var area=SystemParameters.WorkArea;
    window.Width=Math.Max(window.MinWidth,Math.Min(window.Width,area.Width-12));
    window.Height=Math.Max(window.MinHeight,Math.Min(window.Height,area.Height-12));
    bool preview=args.Length>0 && args[0]=="--preview";
#if AIR5_DEMO
    bool demo=true;
#else
    bool demo=args.Length>0 && args[0]=="--demo";
#endif
    if(preview) {
     var view=new Controller(window,false,false,true);
     view.TestDesign();
     SaveView(window,948,644,"Onizleme.png");
     view.TestTheme(false);
     SaveView(window,948,644,"Acik.png");
     view.TestTheme(true);
     SaveView(window,948,644,"Koyu.png");
     ((Button)window.FindName("TransparencyButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     ((Button)window.FindName("GameButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     ((Button)window.FindName("RefreshButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     view.TestTheme(false); view.TestTheme(true);
     SaveView(window,948,644,"Seffaflik.png");
     view.Demo(false);
     view.TestTheme(false); view.TestTheme(true);
     SaveView(window,800,556,"Bekleme.png");
     view.PreviewSettings(false);
     SaveView(window,948,644,"Ayarlar.png");
     view.TestTheme(false); view.PreviewSettings(true);
     SaveView(window,800,556,"Guncelleme.png");
     view.FinishPreview();
     return 0;
    }
    bool trayTest=args.Length>0 && args[0]=="--tray-test";
    bool startHidden=!(args.Length>0 && args[0]=="--show");
    var controller=new Controller(window,!trayTest && !demo,startHidden && !demo,demo);
    if(trayTest) window.Loaded+=delegate { window.Dispatcher.BeginInvoke(new Action(delegate { try { controller.TestTray(); } catch(Exception ex) { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tray-test-error.txt"),ex.ToString()); app.Shutdown(1); } })); };
    if(!trayTest && !demo) window.Loaded+=delegate { window.Dispatcher.BeginInvoke(new Action(delegate { Updates.SignalReady(args); })); };
    app.Run(window); return 0;
   } catch(Exception ex) { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"startup-error.txt"),ex.ToString()); if(args.Length==0) MessageBox.Show(ex.Message,"Air5 Control",MessageBoxButton.OK,MessageBoxImage.Error); return 1; }
  }
  static void SaveView(Window window,int width,int height,string name) {
   var root=(FrameworkElement)window.Content;
   root.Measure(new System.Windows.Size(width,height)); root.Arrange(new System.Windows.Rect(0,0,width,height)); root.UpdateLayout();
   var image=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32); image.Render(root);
   var encoder=new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(image));
   using(var output=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name))) encoder.Save(output);
  }
  static async Task ConnectionTest() {
   var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"connection-test.txt");
   using(var b=new Earbuds()) {
    try {
     await b.Connect(); File.WriteAllText(path,"Connected\r\n");
     foreach(int code in new[]{9,6,7,35,16}) { var reply=await b.Query(code); File.AppendAllText(path,code+": "+(reply==null?"No reply":BitConverter.ToString(reply))+"\r\n"); }
    } catch(Exception ex) { File.WriteAllText(path,ex.ToString()); }
   }
  }
  static void CheckReads(int?[] values,int count,int? expected) {
   int i=0,observed=0;
   var result=Earbuds.VerifySetting(1,delegate { return Task.FromResult(values[i++]); },
    delegate(int ms) { return Task.FromResult(0); },
    delegate(int n,int? value) { observed=n; }).GetAwaiter().GetResult();
   if(i!=count || observed!=count || result!=expected) throw new Exception("Verification sequence failed");
  }
  static void Test() {
   Updates.Test();
   CheckReads(new int?[]{1},1,1);
   CheckReads(new int?[]{2,2,1},3,1);
   CheckReads(new int?[]{0,0,0,0},4,0);
   CheckReads(new int?[]{null},1,null);
   var gate=new AudioGate(); var time=new DateTime(2026,10,17,0,0,0,DateTimeKind.Utc);
   var absent=new AudioSnapshot(); var active=new AudioSnapshot(){Ready=true,EndpointId="Air5-output"};
   if(gate.Observe(absent,time) || gate.Observe(active,time) || gate.Observe(active,time.AddSeconds(7))) throw new Exception("Audio gate opened before stable");
   if(!gate.Observe(active,time.AddSeconds(8))) throw new Exception("Stable audio gate failed");
   if(gate.Observe(absent,time.AddSeconds(9)) || gate.Observe(active,time.AddSeconds(10)) || gate.Observe(active,time.AddSeconds(17))) throw new Exception("Audio gate failed to reset after loss");
   if(!gate.Observe(active,time.AddSeconds(18))) throw new Exception("Audio gate recovery failed");
   if(gate.Observe(new AudioSnapshot(){Ready=true,EndpointId="Another-output"},time.AddSeconds(19))) throw new Exception("Endpoint replacement not settled");
   if(gate.Observe(new AudioSnapshot(){Ready=true},time.AddSeconds(30))) throw new Exception("Missing endpoint allowed");
   foreach(uint state in new uint[]{0,2,4,8}) if(AudioOutput.IsUsable("Headphones (SOUNDPEATS Air5 Pro)",state)) throw new Exception("Inactive endpoint allowed");
   if(!AudioOutput.IsUsable("Kulaklık (SOUNDPEATS Air5 Pro)",1) || AudioOutput.IsUsable("Speakers",1) || AudioOutput.IsUsable("SOUNDPEATS Air5 Pro+",1)) throw new Exception("Audio endpoint matching failed");
   foreach(int state in new[]{0,1}) {
    byte[] packet=Earbuds.GamePacket(state); Earbuds.Validate(packet);
    if(BitConverter.ToString(packet)!="00-0A-03-0F-0"+state || Earbuds.Scalar(new byte[]{0,10,131,14,0,(byte)state},14,1)!=state) throw new Exception("Game packet or reply failed");
   }
   if(Earbuds.Scalar(new byte[]{0,10,131,14,1,1},14,1)!=null || Earbuds.Scalar(new byte[]{0,10,131,14,0,2},14,1)!=null) throw new Exception("Invalid game reply accepted");
   bool gameRejected=false; try { Earbuds.GamePacket(2); } catch(ArgumentException) { gameRejected=true; } if(!gameRejected) throw new Exception("Invalid game state allowed");
   var retry=new ReconnectSchedule(); var now=new DateTime(2026,10,17,0,0,0,DateTimeKind.Utc);
   if(!retry.Due(now)) throw new Exception("Initial connection not due");
   for(int i=0;i<4;i++) { retry.Failed(now); if(retry.Due(now.AddSeconds(14)) || !retry.Due(now.AddSeconds(15))) throw new Exception("Retry timing failed"); now=now.AddSeconds(15); }
   retry.Connected(); if(!retry.Due(now)) throw new Exception("Reconnect reset failed");
   if(Startup.Command(@"C:\Air5 Test\Air5-Control.exe")!="\"C:\\Air5 Test\\Air5-Control.exe\" --tray") throw new Exception("Startup command quoting failed");
   foreach(int code in new[]{6,7,9,14,16,35}) Earbuds.Validate(Earbuds.GetPacket(code));
   foreach(int mode in new[]{0,1,2}) {
    var packet=Earbuds.ModePacket(mode); Earbuds.Validate(packet);
    if(BitConverter.ToString(packet)!="00-0A-03-11-0"+mode) throw new Exception("Incorrect mode packet");
    if(Earbuds.Scalar(new byte[]{0,10,131,16,0,(byte)mode},16,2)!=mode) throw new Exception("Mode decode failed");
   }
   foreach(int mode in new[]{-1,3,256}) {
    bool rejected=false; try { Earbuds.ModePacket(mode); } catch(ArgumentException) { rejected=true; }
    if(!rejected) throw new Exception("Invalid mode allowed");
   }
   foreach(var bad in new[]{new byte[]{0,29,14,1,17},new byte[]{0,10,3,5},new byte[]{0,10,3,17,3},new byte[]{0,10,3,15,2}}) {
    bool rejected=false; try { Earbuds.Validate(bad); } catch(ArgumentException) { rejected=true; } if(!rejected) throw new Exception("Forbidden packet accepted");
   }
   if(Earbuds.Scalar(new byte[]{0,10,131,35,0,255},35,100)!=null) throw new Exception("Unknown battery decoded as percentage");
   if(Earbuds.Scalar(new byte[]{0,10,131,6,0,90},6,100)!=90) throw new Exception("Battery decode failed");
   if(Earbuds.Scalar(new byte[]{0,10,131,16,0,2},16,2)!=2) throw new Exception("Mode decode failed");
   if(Earbuds.Scalar(new byte[]{0,10,131,16,1,2},16,2)!=null) throw new Exception("Error accepted");
   File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"self-test.txt"),"PASS: notification-only policy, version approval, notes, update versions, asset URL, invalid signature, unsafe archive, bounded delayed status verification, audio-first gate, eight-second stability, loss/reset/recovery, endpoint replacement, inactive/wrong endpoint rejection; exact game packets and replies; invalid game state/error rejection; retry schedule; startup command; ANC packets/replies; EQ/reset blocked; battery validation.");
  }
 }
}
