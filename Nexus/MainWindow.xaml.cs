using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Nexus;
public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly PerformanceSampler _sampler = new();
    private readonly DispatcherTimer _autoCloseTimer = new() { Interval = TimeSpan.FromSeconds(10) };
    private readonly HashSet<int> _closeRequestsSent = new();
    private readonly Dictionary<string,string> _safeCandidates = new(StringComparer.OrdinalIgnoreCase)
    {
        ["OneDrive"]="Microsoft OneDrive sync client",
        ["Discord"]="Discord messenger",
        ["Spotify"]="Spotify music player",
        ["Teams"]="Microsoft Teams (classic)",
        ["ms-teams"]="Microsoft Teams",
        ["AdobeIPCBroker"]="Adobe background helper",
        ["Creative Cloud"]="Adobe Creative Cloud"
    };
    private readonly List<CheckBox> _candidateChecks = new();
    public MainWindow()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => RefreshStats();
        Loaded += (_, _) => { RefreshStats(); _timer.Start(); };
        _autoCloseTimer.Tick += (_, _) => AutoCloseSelectedCandidates();
        Closed += (_, _) => { _timer.Stop(); _autoCloseTimer.Stop(); };
    }
    private void RefreshStats()
    {
        CpuText.Text = $"{_sampler.GetCpuUsage():0}%";
        var (used,total) = PerformanceSampler.GetMemory();
        RamText.Text = $"{used:0.0} ГБ";
        RamSub.Text = $"из {total:0.0} ГБ  •  {used/Math.Max(total,0.1)*100:0}%";
        try { ProcText.Text = Process.GetProcesses().Length.ToString(); } catch { ProcText.Text = "—"; }
        UpdatedText.Text = $"Обновлено: {DateTime.Now:HH:mm:ss}";
    }
    private void ShowPage(string title,string subtitle,string body)
    {
        if (body != "gaming" && AutoCloseToggle?.IsChecked == true)
        {
            AutoCloseToggle.IsChecked = false;
            _autoCloseTimer.Stop();
            _closeRequestsSent.Clear();
        }
        PageTitle.Text=title; PageSubtitle.Text=subtitle; SectionTitle.Text=title;
        OverviewPanel.Visibility=Visibility.Collapsed; ProcessList.Visibility=Visibility.Collapsed;
        StorageList.Visibility=Visibility.Collapsed; GameModePanel.Visibility=Visibility.Collapsed;
        SettingsPanel.Visibility=Visibility.Collapsed; StatusText.Text="NEXUS  /  LOCAL";
        OverviewPanel.Visibility=body=="overview"?Visibility.Visible:Visibility.Collapsed;
        if(body=="processes") ProcessList.Visibility=Visibility.Visible;
        if(body=="storage") StorageList.Visibility=Visibility.Visible;
        if(body=="gaming") { GameModePanel.Visibility=Visibility.Visible; StatusText.Text="NEXUS  /  GAME MODE"; BuildGameCandidates(); }
        if(body=="settings") SettingsPanel.Visibility=Visibility.Visible;
    }
    private void Overview_Click(object sender,RoutedEventArgs e) => ShowPage("Система под контролем","Показатели и управление производительностью компьютера.","overview");
    private void Processes_Click(object sender,RoutedEventArgs e)
    {
        ShowPage("Процессы","Просмотр запущенных процессов Windows.","processes");
        ProcessList.Children.Clear();
        foreach(var p in Process.GetProcesses().OrderBy(p=>p.ProcessName).Take(100))
        {
            var row=new DockPanel { Margin=new Thickness(0,5,0,5) };
            row.Children.Add(new TextBlock { Text=p.ProcessName,Foreground=Brushes.Gainsboro,FontSize=12 });
            row.Children.Add(new TextBlock { Text=$"PID {p.Id}",Foreground=new SolidColorBrush(Color.FromRgb(135,147,160)),FontSize=10,HorizontalAlignment=HorizontalAlignment.Right });
            ProcessList.Children.Add(row);
        }
    }
    private void Storage_Click(object sender,RoutedEventArgs e)
    {
        ShowPage("Хранилище","Свободное место на локальных дисках.","storage");
        StorageList.Children.Clear();
        foreach(var d in DriveInfo.GetDrives().Where(d=>d.IsReady))
        {
            var row=new StackPanel{Margin=new Thickness(0,7,0,9)};
            row.Children.Add(new TextBlock{Text=$"{d.Name}  •  {d.DriveFormat}",Foreground=Brushes.Gainsboro,FontSize=13});
            row.Children.Add(new TextBlock{Text=$"Свободно {d.AvailableFreeSpace/1073741824d:0.0} ГБ из {d.TotalSize/1073741824d:0.0} ГБ",Foreground=new SolidColorBrush(Color.FromRgb(145,157,170)),FontSize=11,Margin=new Thickness(0,4,0,0)});
            StorageList.Children.Add(row);
        }
    }
    private void Workspace_Click(object sender,RoutedEventArgs e) => ShowPage("Рабочие места","Сохранение вашей рабочей среды.","workspace");
    private void Settings_Click(object sender,RoutedEventArgs e) => ShowPage("Настройки NEXUS","Экономичный режим и поведение приложения.","settings");
    private void GameMode_Click(object sender,RoutedEventArgs e) => ShowPage("Игровой режим","Освободите ресурсы, закрыв ненужные пользовательские приложения.","gaming");
    private void BuildGameCandidates()
    {
        GameCandidates.Children.Clear(); _candidateChecks.Clear();
        var running=Process.GetProcesses().GroupBy(p=>p.ProcessName,StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.ToList(),StringComparer.OrdinalIgnoreCase);
        foreach(var item in _safeCandidates)
        {
            int count=running.TryGetValue(item.Key,out var list)?list.Count:0;
            var cb=new CheckBox { Content=$"{item.Value}  ·  {(count>0?$"{count} запущено":"не запущено")}", Tag=item.Key, IsEnabled=count>0, IsChecked=false, Foreground=new SolidColorBrush(Color.FromRgb(220,228,235)), FontSize=13, Padding=new Thickness(8,10,8,10), Margin=new Thickness(0,2,0,2) };
            GameCandidates.Children.Add(cb); _candidateChecks.Add(cb);
        }
    }
    private void AutoCloseToggle_Changed(object sender,RoutedEventArgs e)
    {
        if (AutoCloseToggle.IsChecked == true)
        {
            _closeRequestsSent.Clear();
            _autoCloseTimer.Start();
            AutoCloseSelectedCandidates();
        }
        else
        {
            _autoCloseTimer.Stop();
            _closeRequestsSent.Clear();
        }
    }

    private void AutoCloseSelectedCandidates()
    {
        if (AutoCloseToggle?.IsChecked != true) return;
        var selected = _candidateChecks
            .Where(c => c.IsChecked == true && c.IsEnabled)
            .Select(c => (string)c.Tag)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (selected.Count == 0) return;

        int requested = 0;
        foreach (var name in selected)
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                try
                {
                    // Only known optional desktop apps are eligible. No services, drivers,
                    // Windows components, elevated processes or force-kill operations.
                    if (process.MainWindowHandle != IntPtr.Zero &&
                        !_closeRequestsSent.Contains(process.Id) &&
                        process.CloseMainWindow())
                    {
                        _closeRequestsSent.Add(process.Id);
                        requested++;
                    }
                }
                catch { /* inaccessible or already-exited process: leave it alone */ }
                finally { process.Dispose(); }
            }
        }
        if (requested > 0)
        {
            UpdatedText.Text = $"Отправлен штатный запрос закрытия: {requested}";
            RefreshStats();
        }
    }

    private void Optimize_Click(object sender,RoutedEventArgs e)
    {
        var selected = _candidateChecks.Where(c => c.IsChecked == true && c.IsEnabled).ToList();
        if (selected.Count == 0)
        {
            MessageBox.Show("Отметь запущенные приложения, которые действительно не нужны во время игры.",
                "NEXUS — игровой режим", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var names = string.Join(Environment.NewLine, selected.Select(c => "• " + _safeCandidates[(string)c.Tag]));
        var answer = MessageBox.Show(
            "Включить автоматическое сканирование и штатное закрытие выбранных приложений?\n\n" +
            names + "\n\nNEXUS не будет завершать процессы принудительно. Приложения с несохранёнными данными могут показать собственный запрос.",
            "NEXUS — игровой режим", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;
        AutoCloseToggle.IsChecked = true;
        MessageBox.Show("Автоматическое сканирование включено. NEXUS будет проверять выбранные приложения каждые 10 секунд и отправлять обычный запрос на закрытие, если они запущены.",
            "NEXUS", MessageBoxButton.OK, MessageBoxImage.Information);
        RefreshStats();
    }
}
internal sealed class PerformanceSampler
{
    private ulong _idle,_kernel,_user; private bool _hasSample;
    [StructLayout(LayoutKind.Sequential)] private struct FILETIME { public uint Low; public uint High; public ulong Value => ((ulong)High<<32)|Low; }
    [DllImport("kernel32.dll",SetLastError=true)] private static extern bool GetSystemTimes(out FILETIME idle,out FILETIME kernel,out FILETIME user);
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Auto)] private class MEMORYSTATUSEX
    {
        public uint dwLength=(uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)); public uint dwMemoryLoad;
        public ulong ullTotalPhys,ullAvailPhys,ullTotalPageFile,ullAvailPageFile,ullTotalVirtual,ullAvailVirtual,ullAvailExtendedVirtual;
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Auto,SetLastError=true)] private static extern bool GlobalMemoryStatusEx([In,Out] MEMORYSTATUSEX data);
    public double GetCpuUsage()
    {
        if(!GetSystemTimes(out var idle,out var kernel,out var user)) return 0;
        var i=idle.Value; var k=kernel.Value; var u=user.Value;
        if(!_hasSample){_idle=i;_kernel=k;_user=u;_hasSample=true;return 0;}
        var di=i-_idle; var total=(k-_kernel)+(u-_user); _idle=i;_kernel=k;_user=u;
        return total==0?0:Math.Clamp((double)(total-di)/total*100,0,100);
    }
    public static (double used,double total) GetMemory()
    {
        var s=new MEMORYSTATUSEX(); if(!GlobalMemoryStatusEx(s)) return (0,0);
        const double gb=1024d*1024*1024; return ((s.ullTotalPhys-s.ullAvailPhys)/gb,s.ullTotalPhys/gb);
    }
}