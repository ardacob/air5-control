using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Air5Control {
 internal static class Updates {
  const string Repo = "https://github.com/ardacob/air5-control";
  const string Latest = "https://api.github.com/repos/ardacob/air5-control/releases/latest";
  const string FileName = "Air5-Control.exe";
  const string Package = "Air5-Control-win-portable.zip";
  const string Settings = @"Software\Air5Control";
  const int Limit = 32*1024*1024;
  static readonly string Self = Assembly.GetExecutingAssembly().Location;
  static readonly string Folder = Path.GetDirectoryName(Self);
  public static readonly Version Current = Assembly.GetExecutingAssembly().GetName().Version;
  public static string Display { get { return Current.ToString(3); } }
  public enum Policy { Notify, Install, Manual }
  public static Policy Preference {
   get {
    using(var k=Registry.CurrentUser.OpenSubKey(Settings)) {
     if(k==null) return Policy.Notify;
     return ReadPolicy(k.GetValue("UpdatePolicy"),k.GetValue("AutomaticUpdates"));
    }
   }
   set { using(var k=Registry.CurrentUser.CreateSubKey(Settings)) k.SetValue("UpdatePolicy",value.ToString(),RegistryValueKind.String); }
  }
  static Policy ReadPolicy(object choice,object legacy) {
   if(choice==null && Object.Equals(legacy,0)) return Policy.Manual;
   if(Object.Equals(choice,"Manual")) return Policy.Manual;
   return Object.Equals(choice,"Install")?Policy.Install:Policy.Notify;
  }
  public static bool ShouldInstall(Policy mode,bool scheduled,Version approved,Version offered) {
   return offered!=null && offered>Current && (scheduled ? mode==Policy.Install : approved==offered);
  }
  public static string Notes(string body) {
   if(String.IsNullOrWhiteSpace(body)) return "Bu sürüm için not paylaşılmadı.";
   // Only display bounded plain text, never markup, links or commands.
   string clean=Regex.Replace(body.Substring(0,Math.Min(body.Length,12000)),@"[\p{Cf}\x00-\x09\x0B-\x1F]","");
   clean=Regex.Replace(clean,@"!?\[([^\]\n]{1,240})\]\([^\n)]{1,1500}\)","$1");
   clean=Regex.Replace(clean,@"(?m)^#{1,6} +","").Replace("**","").Replace("`","");
   clean=Regex.Replace(clean,@"(?m)^[-*] ","• ").Trim();
   return clean.Length==0?"Bu sürüm için not paylaşılmadı.":clean;
  }
  public static void Log(string message) {
   try {
    string path=Path.Combine(Folder,"update.log");
    string line=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" | "+message+Environment.NewLine;
    if(File.Exists(path) && new FileInfo(path).Length>131072) File.WriteAllText(path,line);
    else File.AppendAllText(path,line);
   } catch {}
  }
  public sealed class Release {
   public string tag_name {get;set;}
   public string body {get;set;}
   public bool? draft {get;set;}
   public bool? prerelease {get;set;}
   public Asset[] assets {get;set;}
  }
  public sealed class Asset {
   public string name {get;set;}
   public string browser_download_url {get;set;}
   public string digest {get;set;}
   public long size {get;set;}
   public string state {get;set;}
  }
  static void Require(bool ok,string error) { if(!ok) throw new InvalidDataException(error); }
  internal static Version ParseTag(string tag) {
   Require(tag!=null && Regex.IsMatch(tag,@"\Av(?:0|[1-9][0-9]{0,4})(?:\.(?:0|[1-9][0-9]{0,4})){2}\z"),"Sürüm etiketi geçersiz.");
   var v=new Version(tag.Substring(1)+".0");
   Require(v.Major<65535 && v.Minor<65535 && v.Build<65535,"Sürüm aralık dışında.");
   return v;
  }
  static Asset GetAsset(Release r,string name,int max) {
   var a=(r.assets??new Asset[0]).SingleOrDefault(x=>x!=null && x.name==name);
   Require(a!=null && a.state=="uploaded" && a.size>0 && a.size<=max,"Güncelleme dosyası eksik veya geçersiz.");
   Require(a.browser_download_url==Repo+"/releases/download/"+r.tag_name+"/"+name,"Paket adresi geçersiz.");
   Require(Regex.IsMatch(a.digest??"",@"\Asha256:[0-9a-f]{64}\z"),"SHA-256 özeti eksik.");
   return a;
  }
  static byte[] ReadBounded(Stream input,int max) {
   using(var output=new MemoryStream()) {
    byte[] buffer=new byte[65536]; int n;
    while((n=input.Read(buffer,0,buffer.Length))!=0) {
     Require(output.Length+n<=max,"Dosya boyutu sınırı aşıldı.");
     output.Write(buffer,0,n);
    }
    return output.ToArray();
   }
  }
  static byte[] Download(string address,int max) {
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   var uri=new Uri(address);
   for(int i=0;i<5;i++) {
    string h=uri.Host;
    Require(uri.Scheme=="https" && uri.IsDefaultPort && uri.UserInfo=="" &&
     (h=="api.github.com" || h=="github.com" || h=="release-assets.githubusercontent.com" || h=="objects.githubusercontent.com"),"Güvenilmeyen sunucu.");
    var request=(HttpWebRequest)WebRequest.Create(uri);
    request.AllowAutoRedirect=false; request.Timeout=20000; request.ReadWriteTimeout=20000;
    request.UserAgent="Air5-Control/"+Display;
    request.Accept=h=="api.github.com"?"application/vnd.github+json":"application/octet-stream";
    using(var response=(HttpWebResponse)request.GetResponse()) {
     int status=(int)response.StatusCode;
     if(status==301 || status==302 || status==303 || status==307 || status==308) {
      uri=new Uri(uri,response.Headers["Location"]); continue;
     }
     Require(status==200 && response.ContentLength<=max,"GitHub dosyası alınamadı.");
     using(var body=response.GetResponseStream()) return ReadBounded(body,max);
    }
   }
   throw new InvalidDataException("Yönlendirme sınırı aşıldı.");
  }
  static string Hash(byte[] bytes) {
   using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
  }
  static byte[] Fetch(Asset asset) {
   var bytes=Download(asset.browser_download_url,(int)asset.size);
   Require(bytes.Length==asset.size && "sha256:"+Hash(bytes)==asset.digest,"GitHub SHA-256 özeti eşleşmedi.");
   return bytes;
  }
  internal static void Authenticate(byte[] zip,byte[] signature) {
   Require(signature.Length==384 && zip.Length<=Limit,"İmza veya paket boyutu geçersiz.");
   using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("UpdatePublicKey"))
   using(var reader=new StreamReader(input))
   using(var rsa=new RSACryptoServiceProvider(new CspParameters(24){Flags=CspProviderFlags.CreateEphemeralKey})) {
    rsa.PersistKeyInCsp=false;
    rsa.FromXmlString(reader.ReadToEnd());
    Require(rsa.VerifyData(zip,CryptoConfig.MapNameToOID("SHA256"),signature),"Paket imzası doğrulanamadı.");
   }
  }
  internal static byte[] MainFile(byte[] zip) {
   using(var archive=new ZipArchive(new MemoryStream(zip,false),ZipArchiveMode.Read)) {
    var e=archive.Entries.SingleOrDefault(x=>x.FullName.Replace('\\','/')=="Air5-Control/"+FileName);
    Require(e!=null && e.Length>0 && e.Length<=Limit,"Uygulama pakette bulunamadı.");
    using(var stream=e.Open()) {
     byte[] data=ReadBounded(stream,(int)e.Length);
     Require(data.Length==e.Length,"Eksik uygulama dosyası.");
     return data;
    }
   }
  }
  static void WriteNew(string path,byte[] bytes) {
   using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
    file.Write(bytes,0,bytes.Length); file.Flush(true);
   }
  }
  static void CheckIdentity(string path,Version v) {
   var name=AssemblyName.GetAssemblyName(path);
   Require(name.Name=="Air5-Control" && name.Version==v,"Paket ve GitHub sürümü eşleşmedi.");
  }
  static void Remove(string path) { try { File.Delete(path); } catch {} }
  public sealed class Candidate : IDisposable {
   public readonly string Token=Guid.NewGuid().ToString("N");
   public Version Version;
   public string FilePath(string suffix) { return Path.Combine(Folder,".air5-"+Token+suffix); }
   public void Dispose() { Remove(FilePath(".zip")); Remove(FilePath(".sig")); Remove(FilePath(".new")); Remove(FilePath(".exe")); }
  }
  public static Release Query() {
   var json=Encoding.UTF8.GetString(Download(Latest,1024*1024));
   var release=new JavaScriptSerializer().Deserialize<Release>(json);
   Require(release!=null && release.draft==false && release.prerelease==false,"Kararlı sürüm bulunamadı.");
   ParseTag(release.tag_name);
   return release;
  }
  public static Candidate Check(bool audit=false) { return Prepare(Query(),audit); }
  public static Candidate Prepare(Release release,bool audit=false) {
   Require(release!=null && release.draft==false && release.prerelease==false,"Kararlı sürüm bulunamadı.");
   var version=ParseTag(release.tag_name);
   if(version<Current || (!audit && version==Current)) return null;
   Asset pkg=GetAsset(release,Package,Limit), sig=GetAsset(release,Package+".sig",384);
   var signature=Fetch(sig); var zip=Fetch(pkg);
   Authenticate(zip,signature);
   var candidate=new Candidate { Version=version };
   try {
    WriteNew(candidate.FilePath(".new"),MainFile(zip));
    CheckIdentity(candidate.FilePath(".new"),version);
    Remove(candidate.FilePath(".new"));
    WriteNew(candidate.FilePath(".zip"),zip);
    WriteNew(candidate.FilePath(".sig"),signature);
    return candidate;
   } catch { candidate.Dispose(); throw; }
  }
  static Process Start(string path,string args) {
   return Process.Start(new ProcessStartInfo(path,args){UseShellExecute=false,WorkingDirectory=Folder});
  }
  static string EventName(string id) { return @"Local\Air5-Ready-"+id; }
  static bool TokenValid(string id) { return Regex.IsMatch(id??"",@"\A[a-f0-9]{32}\z"); }
  public static void Begin(Candidate c,bool show) {
   Require(Path.GetFileName(Self).Equals(FileName,StringComparison.OrdinalIgnoreCase),"Uygulama adı Air5-Control.exe olmalı.");
   string worker=c.FilePath(".exe");
   File.Copy(Self,worker,false);
   using(var parent=Process.GetCurrentProcess())
   using(var ready=new EventWaitHandle(false,EventResetMode.AutoReset,EventName(c.Token)+"-worker"))
   using(var proc=Start(worker,"--apply "+c.Token+" "+parent.Id+" "+parent.StartTime.ToUniversalTime().Ticks+" v"+c.Version.ToString(3)+(show?" show":" tray"))) {
    Require(ready.WaitOne(10000),"Güncelleme yardımcısı başlatılamadı.");
   }
  }
  public static void SignalReady(string[] args) {
   if(args.Length!=3 || args[1]!="--updated" || !TokenValid(args[2])) return;
   string id=args[2];
   try {
    using(var e=EventWaitHandle.OpenExisting(EventName(id))) e.Set();
    Log("READY v"+Display);
    CleanupWorker(id);
   } catch(WaitHandleCannotBeOpenedException) {}
  }
  static async void CleanupWorker(string id) {
   string worker=Path.Combine(Folder,".air5-"+id+".exe");
   for(int i=0;i<10 && File.Exists(worker);i++) {
    await System.Threading.Tasks.Task.Delay(1000); Remove(worker);
   }
  }
  static byte[] Local(string path,int limit) {
   using(var s=File.OpenRead(path)) return ReadBounded(s,limit);
  }
  static void Replace(string from,string to,string backup) {
   for(int i=0;;i++) {
    try { File.Replace(from,to,backup); return; }
    catch(IOException) { if(i>=8) throw; Thread.Sleep(300); }
   }
  }
  // The helper has no configurable installation directory or executable name.
  public static int Apply(string[] args) {
   if(args.Length!=6 || !TokenValid(args[1]) || Path.GetFileName(Self)!=".air5-"+args[1]+".exe") return 2;
   string id=args[1], target=Path.Combine(Folder,FileName);
   string prefix=Path.Combine(Folder,".air5-"+id);
   string backup=target+".previous", stage=prefix+".new";
   string launch=args[5]=="show"?"--show":"--tray";
   bool parentExited=false, swapped=false;
   try {
    Version version=ParseTag(args[4]);
    Require(version>Current,"Yeni sürüm gerekli.");
    using(var parent=Process.GetProcessById(int.Parse(args[2]))) {
     Require(parent.StartTime.ToUniversalTime().Ticks==long.Parse(args[3]) &&
      String.Equals(parent.MainModule.FileName,target,StringComparison.OrdinalIgnoreCase),"İşlem doğrulanamadı.");
     Require(Hash(Local(Self,Limit))==Hash(Local(target,Limit)),"Çalışan uygulama değişti.");
     using(var e=EventWaitHandle.OpenExisting(EventName(id)+"-worker")) e.Set();
     Require(parent.WaitForExit(90000),"Uygulama kapanmadı."); parentExited=true;
    }
    var zip=Local(prefix+".zip",Limit);
    Authenticate(zip,Local(prefix+".sig",384));
    byte[] payload=MainFile(zip);
    WriteNew(stage,payload);
    CheckIdentity(stage,version);
    Require(Hash(Local(Self,Limit))==Hash(Local(target,Limit)),"Hedef sürüm değişti.");
    using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,EventName(id))) {
     Replace(stage,target,backup); swapped=true;
     Require(Hash(Local(target,Limit))==Hash(payload),"Kurulum doğrulanamadı.");
     using(var child=Start(target,launch+" --updated "+id)) {
      for(int i=0;i<150 && !child.HasExited;i++) {
       if(ready.WaitOne(200) && !child.WaitForExit(1500)) {
        Log("INSTALLED "+args[4]); return 0;
       }
      }
      if(!child.HasExited) { child.Kill(); child.WaitForExit(5000); }
      throw new InvalidOperationException("Yeni uygulama başlatılamadı.");
     }
    }
   } catch(Exception ex) {
    Log("UPDATE_FAILED "+ex.GetType().Name+" "+ex.Message);
    if(parentExited) {
     try {
      if(swapped) { Replace(backup,target,null); Log("ROLLBACK v"+Display); }
      if(Hash(Local(Self,Limit))==Hash(Local(target,Limit))) {
       using(var previous=Start(target,launch+" --restored "+id)) {}
      }
     } catch(Exception recovery) { Log("RECOVERY_FAILED "+recovery.Message); }
    }
    return 1;
   } finally { Remove(prefix+".zip"); Remove(prefix+".sig"); Remove(stage); }
  }
  public static bool Restored(string[] args) {
   if(args.Length!=3 || args[1]!="--restored" || !TokenValid(args[2])) return false;
   CleanupWorker(args[2]); return true;
  }
  public static void Test() {
   var next=new Version(Current.Major+1,0,0,0);
   Require(ReadPolicy(null,null)==Policy.Notify && ReadPolicy(null,1)==Policy.Notify && ReadPolicy(null,0)==Policy.Manual,"Default policy");
   Require(ReadPolicy("Install",0)==Policy.Install && ReadPolicy("Manual",1)==Policy.Manual,"Saved policy");
   Require(!ShouldInstall(Policy.Notify,true,null,next) && !ShouldInstall(Policy.Manual,true,null,next),"Notify must not install");
   Require(!ShouldInstall(Policy.Install,false,null,next) && ShouldInstall(Policy.Install,true,null,next),"Only scheduled automatic install");
   Require(ShouldInstall(Policy.Notify,false,next,next) && !ShouldInstall(Policy.Notify,false,Current,next),"Approval pinned to displayed version");
   Require(!ShouldInstall(Policy.Install,true,null,Current) && Notes("- **Test** [link](https://example.org)")=="• Test link","Release notes and version gate");
   Require(ParseTag("v2.10.0")>ParseTag("v2.9.9"),"Version order");
   foreach(var s in new[]{"v2.0","v2.1.0-rc.1","v02.1.0","2.1.0","v2.0.0/other","v65536.0.0"}) {
    try { ParseTag(s); throw new Exception("Invalid tag accepted"); } catch(InvalidDataException) {}
   }
   bool rejected=false;
   try { Authenticate(new byte[]{1,2,3},new byte[384]); } catch(InvalidDataException) { rejected=true; }
   Require(rejected,"Invalid signature accepted");
   var r=new Release {tag_name="v2.1.0", assets=new[]{new Asset {name=Package,state="uploaded",size=1,
    digest="sha256:"+new String('a',64),browser_download_url="https://example.com/"+Package}}};
   try { GetAsset(r,Package,Limit); throw new Exception("Invalid URL accepted"); } catch(InvalidDataException) {}
   using(var mem=new MemoryStream()) {
    using(var a=new ZipArchive(mem,ZipArchiveMode.Create,true)) a.CreateEntry("../Air5-Control.exe");
    try { MainFile(mem.ToArray()); throw new Exception("Unsafe entry accepted"); } catch(InvalidDataException) {}
   }
  }
 }
}
