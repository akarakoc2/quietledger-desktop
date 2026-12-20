using System.Diagnostics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Shapes;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using Path=System.IO.Path;
namespace StudyTimer {
public class UI {
    public State D;
    public Brush Ink,Dim,Bg,Surface,Line,Soft;
    public static Brush Gray(byte shade){var b=new SolidColorBrush(Color.FromRgb(shade,shade,shade));b.Freeze();return b;}
    public UI(State d){D=d;Palette();}
    public void Palette(){
        Ink=Gray((byte)(D.DarkMode?244:27)); Dim=Gray((byte)(D.DarkMode?173:96));
        Bg=Gray((byte)(D.DarkMode?27:253)); Surface=Gray((byte)(D.DarkMode?45:239));
        Line=Gray((byte)(D.DarkMode?60:224));Soft=Gray((byte)(D.DarkMode?35:246));
    }
    public static Thickness Pad(double x,double y){return new Thickness(x,y,x,y);}
    public static StackPanel Stack(bool horizontal,params UIElement[] list){
        var s=new StackPanel {Orientation=horizontal?Orientation.Horizontal:Orientation.Vertical};
        foreach(var item in list)s.Children.Add(item);return s;
    }
    public static Grid Pair(FrameworkElement left,FrameworkElement right){
        var g=new Grid();g.ColumnDefinitions.Add(new ColumnDefinition());g.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});
        Grid.SetColumn(right,1);g.Children.Add(left);g.Children.Add(right);return g;
    }
    public static Grid Columns(params FrameworkElement[] list){
        var g=new Grid();
        foreach(var el in list){Grid.SetColumn(el,g.ColumnDefinitions.Count);g.ColumnDefinitions.Add(new ColumnDefinition());g.Children.Add(el);}
        return g;
    }
    public static Border Gap(int n){return new Border {Width=n,Height=n};}
    public Border Rule(){return new Border {Height=1,Background=Line};}
    public Border Box(UIElement child,Brush background,double radius=9,double x=0,double y=0){
        return new Border {Child=child,Background=background,CornerRadius=new CornerRadius(radius),Padding=Pad(x,y)};
    }
    public TextBlock T(string s,double size=14,Brush color=null,bool bold=false){
        return new TextBlock {Text=s,Foreground=color??Ink,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
    }
    public TextBlock Center(string s,double size=14,Brush color=null,bool bold=false){
        var t=T(s,size,color,bold);t.TextAlignment=TextAlignment.Center;return t;
    }
    public Button B(object content,Action click,bool primary=false,bool clear=false,double height=36){
        var b=new Button {Content=content,Foreground=primary?Bg:Ink,Background=primary?Ink:clear?Brushes.Transparent:Surface,
            FontWeight=FontWeights.SemiBold,Height=height,FontSize=13,Cursor=Cursors.Hand,Padding=Pad(13,0)};
        var border=new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty,new CornerRadius(Math.Min(height/2,9)));
        border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
        var host=new FrameworkElementFactory(typeof(ContentPresenter));
        host.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        host.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        border.AppendChild(host);b.Template=new ControlTemplate(typeof(Button)){VisualTree=border};
        var idle=b.Background;var over=primary?Gray((byte)(D.DarkMode?207:55)):Line;
        b.MouseEnter+=(o,e)=>b.Background=over;b.MouseLeave+=(o,e)=>b.Background=idle;
        b.IsEnabledChanged+=(o,e)=>b.Opacity=b.IsEnabled?1:.4;
        b.Click+=(o,e)=>click();return b;
    }
    public FrameworkElement Icon(string id,Brush ink,double size=17){
        string path;
        switch(id){
            case "pin":path="M8,3 L16,3 15,10 19,15 5,15 9,10 Z M12,15 V21";break;
            case "moon":path="M21,14 A9,9 0 1 1 10,3 A8,8 0 0 0 21,14 Z";break;
            case "sun":path="M17,12 A5,5 0 1 1 7,12 A5,5 0 1 1 17,12 M12,2 V4 M12,20 V22 M2,12 H4 M20,12 H22 M5,5 L6.5,6.5 M17.5,17.5 L19,19 M5,19 L6.5,17.5 M17.5,6.5 L19,5";break;
            case "up":path="M5,15 L12,8 19,15";break;
            case "down":path="M5,9 L12,16 19,9";break;
            case "left":path="M15,5 L8,12 15,19";break;
            case "right":path="M9,5 L16,12 9,19";break;
            case "hide":path="M4,12 H20";break;
            case "pause":path="M7.5,5 V19 M16.5,5 V19";break;
            case "play":path="M7,4 L20,12 7,20 Z";break;
            case "finish":path="M4,12 L10,18 20,6";break;
            case "undo":path="M9,3 L3,9 9,15 M4,9 H15 A6,6 0 0 1 15,21 H12";break;
            case "report":path="M4,19 V12 M12,19 V4 M20,19 V9";break;
            case "settings":path="M3,7 H7 M13,7 H21 M3,17 H12 M18,17 H21 M13,7 A3,3 0 1 1 7,7 A3,3 0 1 1 13,7 M18,17 A3,3 0 1 1 12,17 A3,3 0 1 1 18,17";break;
            default:path="M5,12 H19 M12,5 V19";break;
        }
        var c=new Canvas {Width=24,Height=24};
        c.Children.Add(new System.Windows.Shapes.Path {Data=Geometry.Parse(path),Stroke=ink,StrokeThickness=id=="pause"?4:1.9,
            Fill=id=="play"?ink:null,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round});
        return new Viewbox {Width=size,Height=size,Child=c,VerticalAlignment=VerticalAlignment.Center};
    }
    public Button I(string id,string tip,Action click,bool selected=false,double size=32){
        var b=B(Icon(id,Ink),click,false,!selected,size);b.Width=size;b.Padding=new Thickness(0);b.ToolTip=tip;
        System.Windows.Automation.AutomationProperties.SetName(b,tip);return b;
    }
    public TextBox Input(string value){
        return new TextBox {Text=value,FontSize=14,Padding=Pad(10,6),Height=36,VerticalContentAlignment=VerticalAlignment.Center,
            BorderThickness=new Thickness(0),Background=Surface,Foreground=Ink,CaretBrush=Ink};
    }
    public Border Bar(double share,double h=5){
        var fill=Box(null,Ink,h/2);fill.HorizontalAlignment=HorizontalAlignment.Left;fill.Height=h;
        var rail=Box(fill,Line,h/2);rail.Height=h;
        rail.SizeChanged+=(o,e)=>fill.Width=Math.Max(0,Math.Min(1,share))*rail.ActualWidth;return rail;
    }
    public static void At(Canvas c,UIElement child,double x,double y){
        Canvas.SetLeft(child,x);Canvas.SetTop(child,y);c.Children.Add(child);
    }
    public ScrollViewer Scroll(FrameworkElement child){
        var viewer=new ScrollViewer {Content=child,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        var template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(
            @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'>
            <Track Name='PART_Track' Orientation='Vertical' IsDirectionReversed='True'>
              <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0'/></Track.DecreaseRepeatButton>
              <Track.Thumb><Thumb MinHeight='20'><Thumb.Template><ControlTemplate TargetType='Thumb'>
              <Border Width='6' Background='"+(D.DarkMode?"#606060":"#B5B5B5")+@"' CornerRadius='3'/>
              </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
              <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0'/></Track.IncreaseRepeatButton>
            </Track></ControlTemplate>");
        var style=new Style(typeof(System.Windows.Controls.Primitives.ScrollBar));
        style.Setters.Add(new Setter(Control.TemplateProperty,template));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty,6.0));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(3,3,0,3)));
        viewer.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=style;
        return viewer;
    }
    public Window Shell(string title,double width,double height){
        var w=new Window {Title=title,Background=Bg,Foreground=Ink,Width=width,Height=height,FontFamily=new FontFamily("Segoe UI"),
            WindowStartupLocation=WindowStartupLocation.CenterScreen,UseLayoutRounding=true};
        w.SourceInitialized+=(o,e)=>{int dark=D.DarkMode?1:0;try{DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(w).Handle,20,ref dark,4);}catch(EntryPointNotFoundException){}};
        return w;
    }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int value,int size);
    public Window Dialog(Window owner,string title,StackPanel body,double width=430){
        var w=Shell(title,width,420);w.Owner=owner;w.SizeToContent=SizeToContent.Height;w.ResizeMode=ResizeMode.NoResize;
        w.MaxHeight=SystemParameters.WorkArea.Height-20;w.WindowStartupLocation=WindowStartupLocation.CenterScreen;
        body.Margin=new Thickness(25);w.Content=Scroll(body);
        w.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Escape)w.Close();};return w;
    }
    public ContextMenu Menu(){
        return new ContextMenu {Background=Bg,Foreground=Ink,BorderBrush=Line,FontSize=14,Padding=new Thickness(4)};
    }
    public void Item(ContextMenu menu,string label,Action action){
        var item=new MenuItem {Header=label.Replace("_","__"),Padding=Pad(9,6),Foreground=Ink};
        item.Click+=(o,e)=>action();menu.Items.Add(item);
    }
    public void Choices(FrameworkElement anchor,IEnumerable<string> options,Action<string> choose){
        var menu=Menu();foreach(string option in options)Item(menu,option,()=>choose(option));
        menu.PlacementTarget=anchor;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;menu.IsOpen=true;
    }
}

public class Desktop:UI {
    public Store Store;
    public StudyClock Clock;
    public Window Widget;
    public Journal Journal;
    Forms.NotifyIcon tray;
    DispatcherTimer timer;
    Stopwatch watch=new Stopwatch();
    TextBox subject;
    TextBlock time,phase,goal,details;
    Canvas dial;
    Button toggle,finish;
    Border progress;
    string lastSubject;
    bool quitting, savingError, confirmingFinish, resumeAfterPrompt, preparingNew;
    Session preview;
    public Desktop(Store store):base(store.Data){
        Store=store;Clock=new StudyClock(D);
        lastSubject=Clock.Current!=null?Clock.Current.Subject:D.Sessions.Select(x=>x.Subject).LastOrDefault()??"Study";
        Widget=Shell("QuietLedger",350,466);Widget.WindowStyle=WindowStyle.None;Widget.AllowsTransparency=true;
        Widget.Background=Brushes.Transparent;Widget.ResizeMode=ResizeMode.NoResize;
        Widget.WindowStartupLocation=WindowStartupLocation.Manual;
        Widget.Topmost=D.Pinned;
        Widget.Closing+=(o,e)=>{if(!quitting){e.Cancel=true;Hide();}};
        Widget.MouseLeftButtonDown+=(o,e)=>{
            if(e.Handled || e.ButtonState!=MouseButtonState.Pressed)return;
            Widget.DragMove();Clamp();Save();
        };
        var area=SystemParameters.WorkArea;
        Widget.Left=D.X==-1?area.Right-(D.Compact?196:350)-22:D.X;
        Widget.Top=D.Y==-1?area.Top+22:D.Y;
        tray=new Forms.NotifyIcon {Icon=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location),Visible=true,Text="QuietLedger"};
        tray.DoubleClick+=(o,e)=>Show();
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("Show timer",null,(o,e)=>Show());
        var trayStart=menu.Items.Add("Start / pause",null,(o,e)=>Toggle());
        var trayFinish=menu.Items.Add("Finish session",null,(o,e)=>Finish());
        menu.Items.Add("Skip break",null,(o,e)=>Skip());
        var trayContinue=menu.Items.Add("Continue session",null,(o,e)=>ContinueSession());
        var trayUndo=menu.Items.Add("Undo finish (reopen paused)",null,(o,e)=>Reopen(false));
        menu.Opening+=(o,e)=>{
            e.Cancel=confirmingFinish;
            menu.Items[3].Visible=Clock.Resting;
            trayStart.Text=preview!=null?"New session":"Start / pause";
            trayFinish.Enabled=Clock.Current!=null;
            trayContinue.Visible=trayUndo.Visible=Clock.CanUndoFinish;
        };
        menu.Items.Add("Reports",null,(o,e)=>OpenJournal());
        menu.Items.Add("Compact / expand",null,(o,e)=>Compact());
        menu.Items.Add("Light / dark",null,(o,e)=>Theme());
        menu.Items.Add("Exit (pause and save)",null,(o,e)=>Quit());
        tray.ContextMenuStrip=menu;
        Build();Widget.Show();Clamp();
        timer=new DispatcherTimer {Interval=TimeSpan.FromSeconds(1)};
        timer.Tick+=(o,e)=>{if(Clock.Running){Sync();Save();Paint();}else if(DateTime.Today!=paintedDate)Paint();};
        timer.Start();
        SystemEvents.PowerModeChanged+=Power;SystemEvents.SessionSwitch+=Lock;
        Application.Current.SessionEnding+=(o,e)=>{Pause();Save();};
        Application.Current.Exit+=(o,e)=>{timer.Stop();SystemEvents.PowerModeChanged-=Power;SystemEvents.SessionSwitch-=Lock;tray.Dispose();};
    }
    void Power(object o,PowerModeChangedEventArgs e){if(e.Mode==PowerModes.Suspend)Widget.Dispatcher.BeginInvoke((Action)Pause);}
    void Lock(object o,SessionSwitchEventArgs e){if(e.Reason==SessionSwitchReason.SessionLock)Widget.Dispatcher.BeginInvoke((Action)Pause);}
    void Clamp(){
        var scale=PresentationSource.FromVisual(Widget);
        double factor=scale==null?1:scale.CompositionTarget.TransformToDevice.M11;
        var screen=Forms.Screen.FromPoint(new System.Drawing.Point((int)((Widget.Left+Widget.Width/2)*factor),(int)((Widget.Top+Widget.Height/2)*factor))).WorkingArea;
        Widget.Left=Math.Max(screen.Left/factor,Math.Min(Widget.Left,screen.Right/factor-Widget.Width));
        Widget.Top=Math.Max(screen.Top/factor,Math.Min(Widget.Top,screen.Bottom/factor-Widget.Height));
        D.X=(int)Widget.Left;D.Y=(int)Widget.Top;
    }
    public bool Save(){
        if(savingError)return false;
        try{Store.Save();return true;}catch(Exception ex){
            Clock.Pause();savingError=true;Build();
            MessageBox.Show("The timer is paused. Your latest changes could not be saved.\n"+ex.Message,"QuietLedger");
            savingError=false;return false;
        }
    }
    void Sync(){
        if(!Clock.Running)return;
        var delta=watch.Elapsed.TotalSeconds;watch.Restart();Clock.Advance(delta);
        if(Clock.Signal!=null){
            tray.ShowBalloonTip(4500,"QuietLedger",Clock.Signal,Forms.ToolTipIcon.Info);
            System.Media.SystemSounds.Asterisk.Play();Clock.Signal=null;Build();
        }
    }
    public void Pause(){resumeAfterPrompt=false;Sync();Clock.Pause();Save();Build();}
    public void Toggle(){
        if(preview!=null){PrepareNew();return;}
        if(Clock.Running){Pause();return;}
        if(subject!=null && !D.Compact && Clock.Current==null)lastSubject=subject.Text.Trim();
        if(string.IsNullOrWhiteSpace(lastSubject)){if(D.Compact)Compact();subject.Focus();return;}
        Clock.Start(lastSubject,DateTime.UtcNow);watch.Restart();Save();Build();
    }
    void PrepareNew(){
        preparingNew=true;
        if(Journal!=null)Journal.Win.Close();
        if(D.Compact)Compact();else Build();
        Show();subject.Focus();subject.SelectAll();
    }
    public void ContinueSession(){Reopen(true);}
    void Reopen(bool start){
        bool reopened=start?Clock.ContinueSession(DateTime.UtcNow):Clock.UndoFinish();
        if(!reopened)return;
        if(start)watch.Restart();
        if(!Save()){Clock.Finish();Build();return;}
        if(Journal!=null)Journal.Win.Close();
        Build();
        Show();
    }
    bool ConfirmFinish(){
        var owner=Journal!=null?Journal.Win:Widget;
        var rounds=Clock.Current.CompletedRounds;
        var status=Clock.Resting?Clock.Phase:Clock.Phase+"  ·  Round "+(D.Rounds%4+1)+" of 4";
        var subject=T(Clock.Current.Subject,16,Ink,true);subject.ToolTip=Clock.Current.Subject;
        var summary=Stack(false,subject,Gap(5),T(status,14,Dim),Gap(16),
            Pair(T("Study time",14,Dim),T(Reports.Duration(Clock.Studied),16,Ink,true)),Gap(8),
            Pair(T("Completed rounds",14,Dim),T(rounds.ToString(),16,Ink,true)));
        var message=T("Your time and rounds will be saved. Choose Continue session to pick up here or New session to reset the counter to 0.",14);
        message.TextWrapping=TextWrapping.Wrap;
        var body=Stack(false,T("Finish this session?",22,Ink,true),Gap(18),Box(summary,Soft,12,16,14),Gap(15),message,Gap(20));
        var w=Dialog(owner,"Pomodoro",body,408);
        var keep=B("Keep session",()=>w.DialogResult=false,true,false,40);
        var end=B("Save and finish",()=>w.DialogResult=true,false,false,40);
        keep.Margin=new Thickness(0,0,5,0);end.Margin=new Thickness(5,0,0,0);
        body.Children.Add(Columns(keep,end));
        w.Loaded+=(o,e)=>keep.Focus();
        return w.ShowDialog()==true;
    }
    public void Finish(){
        if(Clock.Current==null||confirmingFinish)return;
        Sync();
        if(D.Pomodoro){
            resumeAfterPrompt=Clock.Running;
            Clock.Pause();
            if(!Save()){resumeAfterPrompt=false;return;}
            Build();
            confirmingFinish=true;
            bool confirmed;
            try{confirmed=ConfirmFinish();}finally{confirmingFinish=false;}
            bool resume=resumeAfterPrompt;resumeAfterPrompt=false;
            if(!confirmed){if(resume)Toggle();return;}
        }
        lastSubject=Clock.Current.Subject;Clock.Finish();
        if(!Save())Clock.UndoFinish();
        Build();
        if(Journal!=null)Journal.Refresh();
    }
    void Hide(){Save();Widget.Hide();tray.ShowBalloonTip(1800,"QuietLedger","Double-click the tray icon to return.",Forms.ToolTipIcon.Info);}
    public void Show(){if(Journal!=null){Journal.Win.Activate();return;}Widget.Show();Widget.Activate();Clamp();}
    public void Quit(){Pause();if(!Save())return;quitting=true;Application.Current.Shutdown();}
    void Theme(){D.DarkMode=!D.DarkMode;Palette();Build();if(Journal!=null)Journal.Rebuild();Save();}
    public void Compact(){var right=Widget.Left+Widget.Width;D.Compact=!D.Compact;Build();Widget.Left=right-Widget.Width;Clamp();Save();}
    public void OpenJournal(){
        if(Journal!=null){Journal.Win.Activate();return;}
        Sync();Save();Journal=new Journal(this);
        Journal.Win.Closed+=(o,e)=>{Journal=null;if(!quitting){Build();Show();}};
        Journal.Win.Show();Widget.Hide();
    }
    void Switch(bool pomodoro){
        if(D.Pomodoro==pomodoro)return;
        if(Clock.Resting && MessageBox.Show("End this break and switch to the stopwatch?","QuietLedger",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
        Clock.SetMode(pomodoro);Save();Build();
    }
    void Skip(){Clock.SkipBreak();Save();Build();}
    public void Build(){
        if(subject!=null && subject.IsEnabled)lastSubject=subject.Text.Trim();
        if(Clock.Current!=null){lastSubject=Clock.Current.Subject;preparingNew=false;}
        preview=preparingNew?null:Clock.LastSession;
        if(preview!=null)lastSubject=preview.Subject;
        subject=null;Palette();
        bool mini=D.Compact;
        Widget.Width=mini?196:350;Widget.Height=mini?60:466;
        var menu=Menu();Item(menu,"Reports",OpenJournal);Item(menu,"Timer settings",Settings);
        if(Clock.CanUndoFinish){
            Item(menu,"Continue session",ContinueSession);
            Item(menu,"Undo finish (reopen paused)",()=>Reopen(false));
        }
        if(Clock.Resting)Item(menu,"Skip break",Skip);
        Item(menu,mini?"Expand":"Compact",Compact);Item(menu,"Light / dark",Theme);Item(menu,"Hide",Hide);Item(menu,"Exit (pause and save)",Quit);
        Widget.ContextMenu=menu;
        string label=Clock.Running?"Pause":Clock.Resting?"Resume break":Clock.Current==null?"Start":D.Pomodoro&&Clock.Left==D.FocusMinutes*60?"Start focus":"Resume";
        bool saved=preview!=null;
        bool back=preparingNew&&Clock.CanUndoFinish;
        if(saved)label="Continue session";
        var primaryIcon=Icon(Clock.Running?"pause":"play",Bg,mini?19:17);
        toggle=B(mini?(saved?(object)"Continue":primaryIcon):Stack(true,primaryIcon,Gap(saved?4:7),T(label,saved?13:14,Bg,true)),
            saved?(Action)ContinueSession:Toggle,true,false,mini?38:44);
        string finishLabel=saved?"New session":back?"Back":"Finish";
        var symbol=Icon(saved?"plus":back?"left":"finish",Ink,mini?19:17);
        finish=B(mini?(object)symbol:Stack(true,symbol,Gap(7),T(finishLabel,14,Ink,true)),()=>{
            if(saved)PrepareNew();
            else if(back){preparingNew=false;Build();}
            else Finish();
        },false,false,mini?38:44);
        if(saved)toggle.Padding=finish.Padding=Pad(4,0);
        toggle.ToolTip=saved?label+" · "+preview.Subject:label+" · "+Clock.Phase;
        finish.ToolTip=saved?"Choose a subject for a new session":back?"Back to saved session":"Finish and save";
        finish.IsEnabled=Clock.Current!=null||saved||back;
        System.Windows.Automation.AutomationProperties.SetName(toggle,label);
        System.Windows.Automation.AutomationProperties.SetName(finish,saved||back?finishLabel:"Finish session");
        if(mini){
            var grip=new Canvas {Height=38,Width=26,Cursor=Cursors.SizeAll,Background=Brushes.Transparent,ToolTip="Drag to move"};
            for(int i=0;i<6;i++)At(grip,new Ellipse {Width=3,Height=3,Fill=Dim},8+i%2*7,10+i/2*7);
            toggle.Padding=finish.Padding=new Thickness(0);toggle.Width=finish.Width=40;
            if(saved){toggle.Width=76;finish.Width=34;}
            var strip=Stack(true,grip,Gap(saved?3:9),toggle,Gap(saved?4:8),finish,Gap(saved?3:8),I("down","Expand",Compact,false,saved?32:38));
            strip.HorizontalAlignment=HorizontalAlignment.Center;strip.VerticalAlignment=VerticalAlignment.Center;
            Widget.Content=Frame(strip);Paint();return;
        }
        var header=Pair(T("QuietLedger",15,Ink,true),Stack(true,I("pin",D.Pinned?"Unpin":"Keep on top",()=>{Widget.Topmost=D.Pinned=!D.Pinned;Build();Save();},D.Pinned),
            I(D.DarkMode?"sun":"moon","Change theme",Theme),I("up","Compact mode",Compact),I("hide","Hide to tray",Hide)));
        header.Cursor=Cursors.SizeAll;
        var normal=B("Stopwatch",()=>Switch(false),!D.Pomodoro,D.Pomodoro,32);
        var pomo=B("Pomodoro",()=>Switch(true),D.Pomodoro,!D.Pomodoro,32);
        if(Clock.Running){(D.Pomodoro?normal:pomo).IsEnabled=false;(D.Pomodoro?normal:pomo).ToolTip="Pause to change mode";}
        var modes=Pair(Box(Columns(normal,pomo),Soft,10,3,3),I("settings","Pomodoro settings",Settings,false,38));
        subject=Input(lastSubject);subject.MaxLength=100;subject.IsEnabled=Clock.Current==null&&!saved;
        subject.Background=Brushes.Transparent;subject.Padding=Pad(9,0);
        subject.GotKeyboardFocus+=(o,e)=>((TextBox)o).SelectAll();
        subject.KeyDown+=(o,e)=>{if(e.Key==Key.Enter)Toggle();};
        Button pick=null;pick=I("down","Choose a recent subject",()=>Choices(pick,D.Sessions.AsEnumerable().Reverse().Select(x=>x.Subject).Distinct().DefaultIfEmpty("Study"),x=>subject.Text=x));
        pick.IsEnabled=subject.IsEnabled;
        var field=Box(Pair(subject,pick),Surface,9,3,1);
        dial=new Canvas {Width=184,Height=184};
        time=Center("",D.Pomodoro?44:33,Ink,true);System.Windows.Documents.Typography.SetNumeralAlignment(time,FontNumeralAlignment.Tabular);
        phase=Center("",12,Dim,true);
        details=Center("",12,Dim);
        var face=new Grid {Height=184};face.Children.Add(dial);
        var center=Stack(false,phase,Gap(1),time,Gap(2),details);center.VerticalAlignment=VerticalAlignment.Center;
        face.Children.Add(center);
        if(Clock.Resting){
            var skip=B("Skip break",Skip,false,true,24);skip.Width=105;center.Children.Remove(details);center.Children.Add(skip);
        }
        toggle.Margin=new Thickness(0,0,5,0);finish.Margin=new Thickness(5,0,0,0);
        goal=T("",13,Ink,true);
        var journal=B(Stack(true,Icon("report",Ink,15),Gap(6),T("Reports",13,Ink,true)),OpenJournal,false,true,32);
        journal.Padding=Pad(5,0);
        progress=Box(null,Line,3);progress.Height=5;
        var body=Stack(false,header,Gap(11),modes,Gap(10),field,Gap(10),face,Gap(11),Columns(toggle,finish),Gap(10),Pair(goal,journal),Gap(5),progress);
        body.Margin=new Thickness(20,12,20,12);Widget.Content=Frame(body);Paint();
    }
    Border Frame(UIElement content){
        var f=Box(content,Bg,D.Compact?17:20);f.BorderThickness=new Thickness(1);f.BorderBrush=Line;return f;
    }
    DateTime paintedDate;
    public void Paint(){
        paintedDate=DateTime.Today;
        var elapsed=preview==null?Clock.Studied:preview.Seconds;
        bool savedBreak=preview!=null&&D.Pomodoro&&D.LastFinish.RestSeconds>0;
        double remaining=preview==null?Clock.Left:savedBreak?D.LastFinish.RestSeconds:D.FocusMinutes*60-D.LastFinish.FocusElapsed;
        int seconds=(int)Math.Ceiling(remaining);
        string formatted=D.Pomodoro?(seconds/60).ToString("00")+":"+(seconds%60).ToString("00"):Reports.Duration(elapsed);
        tray.Text="QuietLedger · "+(preview!=null?"Saved":Clock.Running?Clock.Phase:Clock.Current==null?"Ready":"Paused")+(D.Compact?"":"  "+formatted);
        if(D.Compact)return;
        time.Text=formatted;
        phase.Text=Clock.Current!=null&&!Clock.Running?"Paused":Clock.Phase;
        if(!Clock.Running && D.Pomodoro && !Clock.Resting && D.Rounds>0 && Clock.Left==D.FocusMinutes*60)phase.Text="Ready";
        details.Text=D.Pomodoro?"Round "+(D.Rounds%4+1)+" of 4":Clock.Current==null?"Ready":Clock.Running?"In session":"Resume anytime";
        if(preview!=null){
            phase.Text=savedBreak?"Saved break":"Session saved";
            details.Text=!D.Pomodoro?"Stopwatch":savedBreak?preview.CompletedRounds+" completed":
                "Round "+(preview.CompletedRounds%4+1)+" of 4";
        }
        int length=savedBreak?(preview.CompletedRounds%4==0?D.LongMinutes:D.ShortMinutes):Clock.Resting?Clock.RestLength:D.FocusMinutes;
        double pct=D.Pomodoro?1-remaining/(60*length):(elapsed%60)/60;
        dial.Children.Clear();
        for(int i=0;i<60;i++){
            double a=i*Math.PI/30,x=Math.Sin(a),y=-Math.Cos(a),r=i%5==0?79:84;
            dial.Children.Add(new Line {X1=92+r*x,Y1=92+r*y,X2=92+89*x,Y2=92+89*y,Stroke=i<pct*60?Ink:i%5==0?Dim:Line,StrokeThickness=i%5==0?2.4:1.55,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
        }
        double today=Reports.Split(D.Sessions,TimeZoneInfo.Local).Where(x=>x.Day==DateTime.Today).Sum(x=>x.Seconds);
        double target=Editing.Goal(D,DateTime.Today)*60;
        goal.Text="Today   "+Editing.Human(today)+(target>0?" / "+Editing.Human(target):"");
        progress.Child=Bar(target>0?today/target:0);
    }
    public void Settings(){
        var body=Stack(false,T("Pomodoro",24,Ink,true),Gap(6),T("A long break follows every fourth focus round.",13,Dim),Gap(21));
        var w=Dialog(Widget,"Timer settings",body);
        var inputs=new List<TextBox>();
        int[] values={D.FocusMinutes,D.ShortMinutes,D.LongMinutes};
        foreach(var name in new[]{"Focus","Short break","Long break"}){
            var input=Input(values[inputs.Count].ToString());input.Width=70;inputs.Add(input);
            body.Children.Add(Pair(T(name),Stack(true,input,Gap(10),T("min",13,Dim))));body.Children.Add(Gap(10));
        }
        var error=T("",12,Dim);error.TextWrapping=TextWrapping.Wrap;body.Children.Add(error);body.Children.Add(Gap(12));
        var save=B("Save timing",()=>{
            for(int i=0;i<3;i++)if(!int.TryParse(inputs[i].Text,out values[i])||values[i]<1||values[i]>(i==0?180:90)){
                error.Text="Use 1–180 focus minutes and 1–90 break minutes.";return;}
            if(D.Pomodoro && Clock.Current!=null && (Clock.Running||Clock.Resting || Clock.Left!=D.FocusMinutes*60)){
                error.Text="Finish this session before changing its timing.";return;}
            if(D.LastFinish!=null&&!D.LastFinish.Stopwatch&&(D.FocusMinutes!=values[0]||D.ShortMinutes!=values[1]||D.LongMinutes!=values[2]))D.LastFinish=null;
            D.FocusMinutes=values[0];D.ShortMinutes=values[1];D.LongMinutes=values[2];
            if(Save()){Build();w.Close();}
        },true);body.Children.Add(save);w.ShowDialog();
    }
}

public static class Program {
    [STAThread] public static void Main(){
        bool first;
        using(var mutex=new System.Threading.Mutex(true,"Local\\QuietLedgerDesktopV2",out first))
        using(var show=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\QuietLedgerShowV2")){
            if(!first){show.Set();return;}
            var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
            try{
                var store=new Store(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data","sessions.json"));
                var desktop=new Desktop(store);
                var listener=System.Threading.ThreadPool.RegisterWaitForSingleObject(show,(state,timedOut)=>{
                    app.Dispatcher.BeginInvoke((Action)desktop.Show);
                },null,System.Threading.Timeout.Infinite,false);
                try{app.Run();}finally{listener.Unregister(null);}
            }catch(Exception e){MessageBox.Show(e.Message,"QuietLedger");}
        }
    }
}
}
