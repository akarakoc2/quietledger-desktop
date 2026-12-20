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
        var bmp=new RenderTargetBitmap(w*2,h*2,192,192,PixelFormats.Pbgra32);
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
            // Leave a two-minute gap between the two sample intervals.
            var startFocus=DateTime.UtcNow.AddMinutes(-27);
            host.Clock.Start("Calculus",startFocus);
            for(int i=0;i<480;i++)host.Clock.Advance(1);
            host.Clock.Pause();host.Build();
            Shot(host.Widget,"timer");
            CheckDialog(host.Widget,host.Finish,"confirm-finish");
            if(host.Clock.Current==null||host.Clock.Running||host.Clock.Studied!=480)throw new Exception("Closing Finish changed the session.");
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
            host.Clock.Start("",startFocus.AddMinutes(10));
            for(int i=0;i<1020;i++)host.Clock.Advance(1);
            host.Clock.Pause();host.Clock.Signal=null;
            host.D.DarkMode=true;host.Compact();
            host.Widget.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
                var modal=host.Widget.OwnedWindows.Cast<Window>().Single();
                Shot(modal,"confirm-break");
                Tree(modal).OfType<Button>().Single(b=>b.Content as string=="Save and finish").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }));
            host.Finish();
            if(!host.Clock.CanUndoFinish)throw new Exception("Missing Undo finish.");
            Shot(host.Widget,"compact-continue");
            host.Compact();Shot(host.Widget,"continue-session");
            Click(host.Widget,"New session");
            if(!host.Clock.CanUndoFinish||host.Clock.Running)throw new Exception("New session discarded the saved session.");
            Click(host.Widget,"Back");Click(host.Widget,"Continue session");
            if(!host.Clock.Running||!host.Clock.Resting||host.D.Rounds!=1||host.Clock.Studied!=1500)throw new Exception("Continue failed.");
            host.Clock.SkipBreak();host.Clock.Finish();host.D.DarkMode=false;host.Build();
            Shot(host.Widget,"continue-focus");
            host.OpenJournal();j=host.Journal;j.Win.Width=760;j.Win.Height=620;j.Tab(1);
            Shot(j.Win,"continue-report");
            Tree(j.Win).OfType<Button>().Single(b=>b.Content as string=="Continue session").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(host.Journal!=null||!host.Clock.Running||host.D.Rounds!=1)throw new Exception("Reports did not resume the saved session.");
            host.Quit();return 0;
        }catch(Exception e){File.WriteAllText(Path.Combine(root,"review-error.txt"),e.ToString());return 1;}
    }
    static void Click(Window window,string name){
        window.UpdateLayout();
        Tree(window).OfType<Button>().Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    static System.Collections.Generic.IEnumerable<DependencyObject> Tree(DependencyObject node){
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++){
            var el=VisualTreeHelper.GetChild(node,i);yield return el;
            foreach(var child in Tree(el))yield return child;
        }
    }
}
