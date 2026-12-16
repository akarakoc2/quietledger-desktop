using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Linq;
using StudyTimer;

class VisualReview {
    static string root=AppDomain.CurrentDomain.BaseDirectory;
    static void Shot(Window window,string file){
        window.UpdateLayout();
        window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
        var element=(FrameworkElement)VisualTreeHelper.GetParent((FrameworkElement)window.Content);
        int w=(int)Math.Ceiling(element.ActualWidth),h=(int)Math.Ceiling(element.ActualHeight);
        var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        var drawing=new DrawingVisual();
        using(var dc=drawing.RenderOpen()){
            dc.DrawRectangle(window.Background,null,new Rect(0,0,w,h));
            dc.DrawRectangle(new VisualBrush(element){Stretch=Stretch.Fill,ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,w,h)},null,new Rect(0,0,w,h));
        }
        bmp.Render(drawing);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
        using(var stream=File.Create(Path.Combine(root,file+".png")))encoder.Save(stream);
    }
    static void CheckDialog(Window owner,Action open,string name){
        owner.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
            var modal=owner.OwnedWindows.Cast<Window>().Single();
            Shot(modal,name);modal.Close();
        }));
        open();
    }
    [STAThread] static int Main(){
        try{
            var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var store=new Store(Path.Combine(root,"fixtures",Guid.NewGuid().ToString(),"journal.json"));
            store.Data.DefaultGoalMinutes=120;
            for(int i=1;i<72;i++){
                if(i%5==0)continue;
                var start=DateTime.Today.AddDays(-i).AddHours(9).ToUniversalTime();
                var s=new Session {Subject=new[]{"Calculus","Algorithms","Reading"}[i%3],Finished=true};
                s.Spans.Add(new SpanEntry {StartUtc=start,EndUtc=start.AddMinutes(33+i*37%170)});
                store.Data.Sessions.Add(s);
            }
            var host=new Desktop(store);
            host.Widget.Topmost=false;
            host.Clock.SetMode(true);
            host.Clock.Start("Calculus",DateTime.UtcNow.AddMinutes(-8));
            for(int i=0;i<480;i++)host.Clock.Advance(1);
            host.Clock.Pause();host.Build();
            Shot(host.Widget,"timer");
            host.Compact();Shot(host.Widget,"compact");host.Compact();
            host.D.DarkMode=true;host.Build();Shot(host.Widget,"timer-dark");
            CheckDialog(host.Widget,host.Settings,"settings");
            host.OpenJournal();var j=host.Journal;
            j.Win.Width=1020;j.Win.Height=800;
            var buttons=Tree(j.Win).OfType<Button>().ToList();
            buttons.First(x=>(string)(x.Content as string)=="Month").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Shot(j.Win,"overview-dark");
            j.D.DarkMode=false;j.Rebuild();Shot(j.Win,"overview");
            j.Tab(1);Shot(j.Win,"sessions");
            CheckDialog(j.Win,()=>Tree(j.Win).OfType<Button>().First(b=>b.Content as string=="Edit").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)),"edit");
            CheckDialog(j.Win,()=>Tree(j.Win).OfType<Button>().First(b=>b.Content as string=="Daily goal").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)),"goal");j.Tab(2);Shot(j.Win,"activity");
            j.Win.Width=760;j.Win.Height=620;j.Tab(0);Shot(j.Win,"small");
            j.Win.Close();
            host.Quit();return 0;
        }catch(Exception e){File.WriteAllText(Path.Combine(root,"review-error.txt"),e.ToString());return 1;}
    }
    static System.Collections.Generic.IEnumerable<DependencyObject> Tree(DependencyObject node){
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++){
            var el=VisualTreeHelper.GetChild(node,i);yield return el;
            foreach(var child in Tree(el))yield return child;
        }
    }
}
