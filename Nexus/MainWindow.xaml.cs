using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Nexus;
public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly PerformanceSampler _sampler = new();
    public MainWindow()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => RefreshStats();
        Loaded += (_, _) => { RefreshStats(); _timer.Start(); };
        Closed += (_, _) => _timer.Stop();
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
        PageTitle.Text=title; SectionTitle.Text=title; PageSubtitle.Text=subtitle; BodyTitle.Text=title; BodyText.Text=body;
        ProcessList.Visibility=Visibility.Collapsed; StorageList.Visibility=Visibility.Collapsed;
    }
    private void Overview_Click(object sender,RoutedEventArgs e)
    {
        ShowPage("Состояние системы","Всё важное о компьютере — в одном спокойном пространстве.","Показатели считываются локально из Windows. Приложение не завершает процессы, не меняет настройки и не удаляет файлы.");
    }
    private void Processes_Click(object sender,RoutedEventArgs e)
    {
        ShowPage("Диспетчер процессов","Активные приложения и их потребление ресурсов.","Список процессов этого компьютера. Завершение процессов пока отключено — добавим безопасное управление с подтверждением.");
        ProcessList.Children.Clear(); ProcessList.Visibility=Visibility.Visible;
        try
        {
            foreach(var p in Process.GetProcesses().OrderByDescending(p=>p.ProcessName).Take(45))
            {
                var row=new DockPanel { Margin=new Thickness(0,3,0,3) };
                row.Children.Add(new TextBlock { Text=p.ProcessName,Foreground=System.Windows.Media.Brushes.Gainsboro,FontSize=12 });
                DockPanel.SetDock(row.Children[0],Dock.Left);
                row.Children.Add(new TextBlock { Text=$"PID {p.Id}",Foreground=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(125,136,148)),FontSize=10,HorizontalAlignment=HorizontalAlignment.Right });
                ProcessList.Children.Add(row);
            }
        } catch { ProcessList.Children.Add(new TextBlock{Text="Не удалось получить список процессов."}); }
    }
    private void Storage_Click(object sender,RoutedEventArgs e)
    {
        ShowPage("Хранилище","Свободное место на локальных дисках.","Данные получены по запросу. NEXUS не сканирует ваши папки и не удаляет файлы автоматически.");
        StorageList.Children.Clear(); StorageList.Visibility=Visibility.Visible;
        foreach(var d in DriveInfo.GetDrives().Where(d=>d.IsReady))
        {
            var row=new StackPanel{Margin=new Thickness(0,5,0,8)};
            row.Children.Add(new TextBlock{Text=$"{d.Name}  •  {d.DriveFormat}",Foreground=System.Windows.Media.Brushes.Gainsboro,FontSize=12});
            row.Children.Add(new TextBlock{Text=$"Свободно {d.AvailableFreeSpace/1073741824d:0.0} ГБ из {d.TotalSize/1073741824d:0.0} ГБ",Foreground=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(135,147,160)),FontSize=10,Margin=new Thickness(0,3,0,0)});
            StorageList.Children.Add(row);
        }
    }
    private void Workspace_Click(object sender,RoutedEventArgs e) => ShowPage("Рабочие места","Сохранение вашей рабочей среды.","Здесь появится сохранение открытых окон и папок. Модуль ещё в разработке.");
    private void Settings_Click(object sender,RoutedEventArgs e) => ShowPage("Настройки NEXUS","Экономичный режим и поведение приложения.","Сейчас NEXUS обновляет показатели раз в три секунды и не выполняет фонового сканирования дисков.");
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
