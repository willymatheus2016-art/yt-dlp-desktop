using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Text.RegularExpressions;
namespace Downloader;
public partial class MainWindow : Window
{
 readonly DownloadEngine engine=new(); CancellationTokenSource? cancellation; bool dark=true;
 public MainWindow(){InitializeComponent();Folder.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads");}
 string Selected(ComboBox box)=>((ComboBoxItem)box.SelectedItem).Content.ToString()!;
 void Folder_Click(object sender,RoutedEventArgs e){var d=new Microsoft.Win32.OpenFolderDialog();if(d.ShowDialog()==true)Folder.Text=d.FolderName;}
 void Theme_Click(object sender,RoutedEventArgs e){dark=!dark;Resources["Surface"]=new SolidColorBrush(dark?Color.FromRgb(15,15,15):Colors.White);Resources["Panel"]=new SolidColorBrush(dark?Color.FromRgb(39,39,39):Color.FromRgb(242,242,242));Resources["Ink"]=new SolidColorBrush(dark?Colors.White:Colors.Black);}
 async void Start_Click(object sender,RoutedEventArgs e){
 if(cancellation!=null)return;
 var urls=Urls.Text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
 if(urls.Length==0||urls.Any(u=>!Uri.TryCreate(u,UriKind.Absolute,out var uri)||(uri.Scheme!="http"&&uri.Scheme!="https"))){Status.Text="Informe endereços HTTP ou HTTPS válidos.";return;}
 if(!Directory.Exists(Folder.Text)){Status.Text="Selecione uma pasta existente.";return;}
 var args=new List<string>{"--newline","-P",Folder.Text,Playlist.IsChecked==true?"--yes-playlist":"--no-playlist"};
 var ff=DownloadEngine.Tool("ffmpeg");if(File.Exists(ff)){args.Add("--ffmpeg-location");args.Add(ff);}
 if(Mode.SelectedIndex==1)args.AddRange(new[]{"-x","--audio-format",Selected(Audio)});
 else if(Mode.SelectedIndex==2)args.AddRange(new[]{"--skip-download","--dump-json"});
 else {var q=Selected(Quality);args.AddRange(new[]{"-f",Quality.SelectedIndex==0?"bv*+ba/b":$"bv*[height<={q}]+ba/b[height<={q}]"});if(Mp4.IsChecked==true)args.AddRange(new[]{"--merge-output-format","mp4"});}
 if(Subs.IsChecked==true)args.AddRange(new[]{"--write-subs","--write-auto-subs"});
 if(Thumb.IsChecked==true)args.Add("--write-thumbnail");
 if(Metadata.IsChecked==true)args.AddRange(new[]{"--embed-metadata","--write-info-json"});
 if(!string.IsNullOrWhiteSpace(Section.Text))args.AddRange(new[]{"--download-sections",Section.Text.Trim()});
 args.AddRange(Extra.Text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries));args.Add("--");args.AddRange(urls);
 await Run(args);
 }
 async void Update_Click(object sender,RoutedEventArgs e){if(cancellation==null)await Run(new[]{"-U"});}
 async Task Run(IEnumerable<string> args){cancellation=new();Start.IsEnabled=false;Cancel.IsEnabled=true;Progress.Value=0;Log.Clear();Status.Text="Executando...";
 try{int code=await engine.RunAsync(args,line=>Dispatcher.BeginInvoke(new Action(()=>{Log.AppendText(line+Environment.NewLine);Log.ScrollToEnd();var m=Regex.Match(line,@"\[download\]\s+(\d+(?:\.\d+)?)%");if(m.Success&&double.TryParse(m.Groups[1].Value,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var n))Progress.Value=n;})),cancellation.Token);Status.Text=code==0?"Concluído":$"Falha ({code})";if(code==0)Progress.Value=100;}
 catch(OperationCanceledException){Status.Text="Cancelado";}catch(Exception ex){Status.Text="Falha ao executar";Log.AppendText(ex.Message);}
 finally{cancellation.Dispose();cancellation=null;Start.IsEnabled=true;Cancel.IsEnabled=false;}}
 void Cancel_Click(object sender,RoutedEventArgs e)=>cancellation?.Cancel();
}