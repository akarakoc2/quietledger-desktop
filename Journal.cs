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
using Microsoft.Win32;

namespace StudyTimer {
public class Journal:UI {
    public Window Win;
    readonly Desktop app;
    readonly DispatcherTimer timer=new DispatcherTimer {Interval=TimeSpan.FromSeconds(10)};
    readonly string[] pages={"Overview","Sessions","Activity"};
    readonly string[] periods={"Day","Week","Month","Year","Custom"};
    int page,kind=1,year=DateTime.Today.Year;
    DateTime from,to;
    string filter;
    StackPanel content;
    ScrollViewer scroll;
    List<DayTotal> rows;
    Dictionary<DateTime,double> totals;
    StudySummary stats;
    bool lastRunning;
    static readonly CultureInfo en=CultureInfo.InvariantCulture;
    static string Date(DateTime d,string pattern){return d.ToString(pattern,en);}
    static string H(double n){return Editing.Human(n);}
    public Journal(Desktop host):base(host.D){
        app=host;Win=Shell("QuietLedger   /   Reports",Math.Min(1060,SystemParameters.WorkArea.Width),Math.Min(830,SystemParameters.WorkArea.Height));
        Win.MinWidth=Math.Min(760,SystemParameters.WorkArea.Width);Win.MinHeight=Math.Min(480,SystemParameters.WorkArea.Height);
        var last=D.Sessions.SelectMany(s=>s.Spans).Select(p=>p.EndUtc.ToLocalTime().Date).DefaultIfEmpty(DateTime.Today).Max();
        SetPeriod(last<DateTime.Today.AddDays(-7)?2:1,last);
        timer.Tick+=(o,e)=>{if(Win.IsEnabled&&(app.Clock.Running||lastRunning)&&!(page==2&&(content.IsKeyboardFocusWithin||content.IsMouseOver)))Refresh();};
        Win.Closed+=(o,e)=>timer.Stop();timer.Start();
    }
    void SetPeriod(int k,DateTime day){
        kind=k;var range=ReportForm.PeriodBounds(kind,day);
        from=range[0];to=range[1];Rebuild();
    }
    void Move(int dir){
        if(page==2){year=Math.Min(9998,Math.Max(1900,year+dir));Rebuild();return;}
        try{
            if(kind==4){int length=(to-from).Days+1;var a=from.AddDays(length*dir);var b=to.AddDays(length*dir);from=a;to=b;Rebuild();return;}
            var date=kind==3?from.AddYears(dir):kind==2?from.AddMonths(dir):from.AddDays(dir*(kind==1?7:1));
            if(date.Year>=1900&&date.Year<=9998)SetPeriod(kind,date);
        }catch(ArgumentOutOfRangeException){}
    }
    void OpenDay(DateTime d){if(d<=DateTime.Today){page=1;SetPeriod(0,d);}}
    public void Tab(int p){if(p==2 && page!=2)year=from.Year;page=p;Rebuild();}
    public void Rebuild(){
        Palette();Win.Background=Bg;Win.Foreground=Ink;
        var tabs=Stack(true);
        for(int i=0;i<pages.Length;i++){
            int index=i;
            var tab=B(T(pages[i],15,page==i?Ink:Dim,true),()=>Tab(index),false,true,40);
            tab.Padding=Pad(3,0);
            var underline=new Border {Height=2,Background=page==i?Ink:Brushes.Transparent};
            tabs.Children.Add(Stack(false,tab,underline));tabs.Children.Add(Gap(24));
        }
        var actions=Stack(true,B("Back to timer",()=>Win.Close(),false,true),Gap(10),B("+  Add time",()=>Edit(null),true));
        var header=Pair(tabs,actions);
        var container=new DockPanel {Margin=new Thickness(30,18,30,16),MinWidth=650};
        var top=Stack(false,header,Rule(),Gap(20));
        Button subject=null;subject=B(Stack(true,T(filter??"All subjects",13,Ink,true),Gap(10),Icon("down",Ink,14)),()=>{
            var menu=Menu();Item(menu,"All subjects",()=>{filter=null;Rebuild();});
            foreach(var name in D.Sessions.Select(x=>x.Subject).Distinct().OrderBy(x=>x))Item(menu,name,()=>{filter=name;Rebuild();});
            menu.PlacementTarget=subject;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;menu.IsOpen=true;
        });subject.MaxWidth=185;
        ((TextBlock)((StackPanel)subject.Content).Children[0]).MaxWidth=125;
        var controls=Stack(true);
        if(page!=2){
            for(int i=0;i<periods.Length;i++){
                int k=i;var item=B(periods[i],()=>{if(k==4)Custom();else SetPeriod(k,from<=DateTime.Today&&to>=DateTime.Today?DateTime.Today:from);},kind==i,kind!=i,32);
                item.Padding=Pad(12,0);controls.Children.Add(item);
            }
        }else controls.Children.Add(T("Study calendar",21,Ink,true));
        top.Children.Add(Pair(page==2?(FrameworkElement)controls:Left(Box(controls,Soft,10,3,3)),subject));
        string range=page==2?year.ToString():kind==3?Date(from,"yyyy"):kind==2?Date(from,"MMMM yyyy"):kind==0?Date(from,"dddd, d MMM yyyy"):Date(from,"d MMM")+" – "+Date(to,"d MMM yyyy");
        var nav=Stack(true,I("left","Previous period",()=>Move(-1)),Gap(3),I("right","Next period",()=>Move(1)),Gap(6),
            B("Today",()=>{if(page==2){year=DateTime.Today.Year;Rebuild();}else SetPeriod(kind==4?0:kind,DateTime.Today);},false,false,32));
        top.Children.Add(Gap(16));top.Children.Add(Pair(T(range,19,Ink,true),nav));top.Children.Add(Gap(12));
        DockPanel.SetDock(top,Dock.Top);container.Children.Add(top);
        var undo=B("Undo last edit",Undo,false,true);undo.IsEnabled=D.Revisions.Count>0;
        var bottom=Stack(false,Rule(),Gap(8),Pair(Stack(true,B("Daily goal",Goal),Gap(6),undo),Stack(true,B("Export CSV",Export,false,true),Gap(6),B("Backup",Backup))));
        DockPanel.SetDock(bottom,Dock.Bottom);container.Children.Add(bottom);
        content=Stack(false);content.Margin=new Thickness(0,0,10,0);
        scroll=Scroll(content);
        container.Children.Add(scroll);Win.Content=Box(container,Bg,0);Refresh();
    }
    static FrameworkElement Left(FrameworkElement el){el.HorizontalAlignment=HorizontalAlignment.Left;return el;}
    DateTime Start {get{return page==2?new DateTime(year,1,1):from;}}
    DateTime End {get{return page==2?new DateTime(year,12,31):to;}}
    bool Match(DayTotal t){return t.Day>=Start&&t.Day<=End&&(filter==null||t.Subject==filter);}
    void Load(){
        rows=Reports.Split(D.Sessions,TimeZoneInfo.Local).Where(Match).ToList();
        stats=Reports.Summarize(rows,Start,End,DateTime.Today);
        totals=rows.GroupBy(x=>x.Day).ToDictionary(x=>x.Key,x=>x.Sum(y=>y.Seconds));
    }
    public void Refresh(){
        lastRunning=app.Clock.Running;double pos=scroll.VerticalOffset;Load();content.Children.Clear();
        if(page==0)Overview();else if(page==1)Sessions();else Activity();
        scroll.ScrollToVerticalOffset(pos);
    }
    void Add(params UIElement[] list){foreach(var el in list)content.Children.Add(el);}
    StackPanel Metric(string name,string value){
        return Stack(false,T(name,13,Dim),Gap(3),T(value,24,Ink,true));
    }
    void Summary(){
        var total=T(H(stats.TotalSeconds),37,Ink,true);total.ToolTip=Reports.Duration(stats.TotalSeconds);
        var values=Columns(Stack(false,T("Time studied",13,Dim),total),Metric("Active days",stats.StudyDays.ToString()),
            Metric("Per elapsed day",H(stats.AverageCalendarSeconds)),Metric("Per study day",H(stats.AverageStudySeconds)));
        Add(Gap(6),values,Gap(19));
    }
    void Overview(){
        Summary();Progress();Chart();Add(Gap(18),Rule(),Gap(17));
        var subjects=Stack(false,T("By subject",18,Ink,true),Gap(12));
        var daily=Stack(false,T("Daily totals",18,Ink,true),Gap(12));
        foreach(var g in rows.GroupBy(x=>x.Subject).OrderByDescending(x=>x.Sum(y=>y.Seconds))){
            double n=g.Sum(x=>x.Seconds);string key=g.Key;
            var row=Pair(T(key,14,Ink,true),T(H(n)+"     "+(n/stats.TotalSeconds*100).ToString("0")+"%",13,Dim));
            var block=Stack(false,row,Gap(8),Bar(n/stats.TotalSeconds),Gap(15));
            block.Background=Brushes.Transparent;block.Cursor=Cursors.Hand;block.ToolTip="Filter by "+key;
            block.MouseLeftButtonUp+=(o,e)=>{filter=key;Rebuild();};subjects.Children.Add(block);
        }
        foreach(var t in totals.OrderByDescending(x=>x.Key)){
            var line=Pair(T(Date(t.Key,"ddd, d MMM"),14),T(H(t.Value),14,Ink,true));
            var day=t.Key;line.Cursor=Cursors.Hand;line.Background=Brushes.Transparent;line.ToolTip=Reports.Duration(t.Value)+" · Open sessions";
            line.MouseLeftButtonUp+=(o,e)=>OpenDay(day);daily.Children.Add(line);daily.Children.Add(Gap(12));
        }
        if(rows.Count==0){
            subjects.Children.Add(T("No sessions in this period.",14,Dim));daily.Children.Add(T("Try a different date or subject.",14,Dim));
        }
        subjects.Margin=new Thickness(0,0,26,0);daily.Margin=new Thickness(26,0,0,0);
        Add(Columns(subjects,daily),Gap(14));
    }
    void Progress(){
        var date=kind==0?from:DateTime.Today;
        var seconds=Reports.Split(D.Sessions,TimeZoneInfo.Local).Where(x=>x.Day==date).Sum(x=>x.Seconds);
        var target=Editing.Goal(D,date)*60;
        Add(Pair(T((date==DateTime.Today?"Today":Date(date,"d MMM"))+"  ·  All subjects",14,Dim),T(H(seconds)+(target>0?" of "+H(target):"  ·  No goal set"),14,Ink,true)),
            Gap(10),Bar(target==0?0:seconds/target),Gap(20));
    }
    void Chart(){
        bool months=stats.CalendarDays>62;
        var series=rows.GroupBy(x=>months?new DateTime(x.Day.Year,x.Day.Month,1):x.Day).ToDictionary(x=>x.Key,x=>x.Sum(y=>y.Seconds));
        var dates=new List<DateTime>();
        for(var d=months?new DateTime(from.Year,from.Month,1):from;d<=to;d=months?d.AddMonths(1):d.AddDays(1))dates.Add(d);
        double max=series.Values.DefaultIfEmpty(0).Max();
        var peak=series.OrderByDescending(x=>x.Value).FirstOrDefault();
        var info=T(max==0?"": "Most time   "+Date(peak.Key,months?"MMM yyyy":"ddd, d MMM")+"   ·   "+H(max),13,Dim);
        var grid=new Grid {Height=164};
        for(int i=0;i<dates.Count;i++){
            var day=dates[i];double n;series.TryGetValue(day,out n);
            var col=new Grid {Background=Brushes.Transparent,ToolTip=Date(day,months?"MMMM yyyy":"ddd, d MMM yyyy")+"   ·   "+Reports.Duration(n)};
            double height=n==0?3:Math.Max(4,110*n/max);
            var bar=Box(null,n==0?Line:n==max?Ink:Dim,Math.Min(5,300.0/dates.Count));
            bar.MaxWidth=52;bar.Height=height;bar.VerticalAlignment=VerticalAlignment.Bottom;
            bar.Margin=new Thickness(dates.Count>35?1:3,0,dates.Count>35?1:3,25);
            col.Children.Add(bar);
            if(dates.Count<=12||i%(int)Math.Ceiling(dates.Count/12.0)==0){
                var label=Center(Date(day,months?"MMM":dates.Count<=7?"ddd":"%d"),12,day==DateTime.Today?Ink:Dim,day==DateTime.Today);
                label.VerticalAlignment=VerticalAlignment.Bottom;col.Children.Add(label);
            }
            if(dates.Count<=7 && n>0){
                var val=Center(H(n),12,Ink,true);val.VerticalAlignment=VerticalAlignment.Bottom;val.Margin=new Thickness(0,0,0,height+30);col.Children.Add(val);
            }
            if(day<=DateTime.Today){
                col.Cursor=Cursors.Hand;col.MouseLeftButtonUp+=(o,e)=>{if(months)SetPeriod(2,day);else OpenDay(day);};
                var normal=bar.Background;col.MouseEnter+=(o,e)=>bar.Background=Ink;col.MouseLeave+=(o,e)=>bar.Background=normal;
            }
            Grid.SetColumn(col,i);grid.ColumnDefinitions.Add(new ColumnDefinition());grid.Children.Add(col);
        }
        Add(Box(Stack(false,Pair(T(months?"Monthly hours":"Daily hours",15,Ink,true),info),grid),Soft,14,17,14));
    }
    void Sessions(){
        var saved=app.Clock.LastSession;
        Add(Pair(T("Sessions",20,Ink,true),T(H(stats.TotalSeconds)+" studied",16,Ink,true)),Gap(10));
        if(rows.Count==0)Add(Gap(22),Center("No sessions here yet. Choose another period or add time.",14,Dim));
        foreach(var s in D.Sessions.Where(x=>x.Spans.Count>0).OrderByDescending(x=>x.Spans.First().StartUtc)){
            double n=Reports.Split(new[]{s},TimeZoneInfo.Local).Where(Match).Sum(x=>x.Seconds);if(n<=0)continue;
            var a=s.Spans.First().StartUtc.ToLocalTime();var b=s.Spans.Last().EndUtc.ToLocalTime();
            var name=T(s.Subject+(s.Finished?"":"   ·   Open"),15,Ink,true);
            var detail=string.IsNullOrWhiteSpace(s.Notes)?s.Spans.Count+" interval"+(s.Spans.Count==1?"":"s"):s.Notes;
            if(s.CompletedRounds>0)detail=s.CompletedRounds+(s.CompletedRounds==1?" round":" rounds")+"   ·   "+detail;
            var note=T(detail,12,Dim);note.ToolTip=detail;
            var date=Stack(false,T(Date(a,"ddd, d MMM yyyy"),14),T(Date(a,"HH:mm")+" – "+Date(b,b.Date==a.Date?"HH:mm":"d MMM HH:mm"),13,Dim));date.Width=182;
            var duration=T(H(n),16,Ink,true);duration.Width=95;duration.ToolTip=Reports.Duration(n)+" in selected period";
            var actions=Stack(true,date,duration);
            if(s==saved){
                actions.Children.Add(B("Continue session",app.ContinueSession,true,false,32));
                actions.Children.Add(Gap(6));
            }
            actions.Children.Add(B("Edit",()=>Edit(s),false,false,32));
            var row=Pair(Stack(false,name,note),actions);
            row.Background=Brushes.Transparent;row.MouseLeftButtonDown+=(o,e)=>{if(e.ClickCount==2)Edit(s);};
            Add(Rule(),Gap(11),row,Gap(11));
        }
    }

    public void Activity(){
        Summary();
        var grid=new Canvas {Width=1000,Height=186,Focusable=true};
        var first=Start.AddDays(-((int)Start.DayOfWeek+6)%7);
        Func<DateTime,int> week=d=>(d-first).Days/7;
        for(int m=1;m<=12;m++){
            var day=new DateTime(year,m,1);At(grid,T(Date(day,"MMM"),14,Dim),49+week(day)*17.5,2);
        }
        for(int i=0;i<7;i+=2)At(grid,T(Date(first.AddDays(i),"ddd"),13,Dim),0,29+i*18);
        var title=T("Daily details",16,Ink,true);var detail=T("Hover over a day for hours by subject. Select it to see sessions.",14,Dim);
        detail.TextWrapping=TextWrapping.Wrap;
        var shades=D.DarkMode?new byte[]{54,92,139,195,247}:new byte[]{230,192,145,86,25};
        int streak=0,longest=0;
        var breakdown=rows.GroupBy(x=>x.Day).ToDictionary(g=>g.Key,g=>string.Join("     ",g.GroupBy(x=>x.Subject).OrderByDescending(x=>x.Sum(y=>y.Seconds)).Select(x=>x.Key+"  "+H(x.Sum(y=>y.Seconds)))));
        for(var d=Start;d<=End;d=d.AddDays(1)){
            var day=d;double n;totals.TryGetValue(day,out n);bool future=day>DateTime.Today;
            streak=n>0?streak+1:0;longest=Math.Max(streak,longest);
            var cell=Box(null,future?Bg:Gray(shades[ActivityGrid.Shade(n)]),3);cell.Width=cell.Height=14.5;
            cell.BorderThickness=new Thickness(1);cell.BorderBrush=day==DateTime.Today?Ink:future?Line:Brushes.Transparent;
            var old=cell.BorderBrush;
            var full=Date(day,"dddd, d MMMM yyyy")+"   ·   "+(future?"Upcoming":Reports.Duration(n));
            string subjects=breakdown.ContainsKey(day)?breakdown[day]:future?"Upcoming day":"No study recorded";
            cell.ToolTip=full+"\n"+subjects;
            cell.MouseEnter+=(o,e)=>{title.Text=full;detail.Text=subjects;cell.BorderBrush=Dim;};
            cell.MouseLeave+=(o,e)=>cell.BorderBrush=old;
            if(!future){cell.Cursor=Cursors.Hand;cell.MouseLeftButtonUp+=(o,e)=>OpenDay(day);}
            At(grid,cell,49+week(day)*17.5,31+((day-first).Days%7)*18);
        }
        var cursor=DateTime.Today.Year==year?DateTime.Today:Start;
        var marker=Box(null,Brushes.Transparent,4);
        marker.BorderBrush=Ink;marker.BorderThickness=new Thickness(2);marker.Width=marker.Height=18;
        marker.Visibility=Visibility.Hidden;marker.IsHitTestVisible=false;grid.Children.Add(marker);
        Action highlight=()=>{
            marker.Visibility=Visibility.Visible;
            Canvas.SetLeft(marker,47+week(cursor)*17.5);Canvas.SetTop(marker,29+((cursor-first).Days%7)*18);
            double n;totals.TryGetValue(cursor,out n);
            title.Text=Date(cursor,"dddd, d MMMM yyyy")+"   ·   "+Reports.Duration(n);
            detail.Text=breakdown.ContainsKey(cursor)?breakdown[cursor]:cursor>DateTime.Today?"Upcoming day":"No study recorded";
        };
        grid.GotKeyboardFocus+=(o,e)=>highlight();
        grid.LostKeyboardFocus+=(o,e)=>marker.Visibility=Visibility.Hidden;
        grid.KeyDown+=(o,e)=>{
            if(e.Key==Key.Enter){OpenDay(cursor);e.Handled=true;return;}
            int delta=e.Key==Key.Up?-1:e.Key==Key.Down?1:e.Key==Key.Left?-7:e.Key==Key.Right?7:0;
            if(delta==0)return;
            var next=cursor.AddDays(delta);if(next.Year==year)cursor=next;
            highlight();e.Handled=true;
        };
        var legend=Stack(true,T("Hours",12,Dim),Gap(16));int j=0;
        foreach(var label in new[]{"0","<1","1–2","2–4","4+"}){
            var square=Box(null,Gray(shades[j++]),3);square.Width=square.Height=12;
            legend.Children.Add(square);legend.Children.Add(Gap(6));legend.Children.Add(T(label,12,Dim));legend.Children.Add(Gap(15));
        }
        Add(Gap(15),new Viewbox {Child=grid,Stretch=Stretch.Uniform},Pair(legend,T("Longest streak   "+longest+" days",13,Dim,true)),
            Gap(24),Rule(),Gap(20),title,Gap(7),detail,Gap(24),Rule(),Gap(16),T("Monthly totals",17,Ink,true),Gap(14));
        var months=totals.GroupBy(x=>x.Key.Month).OrderByDescending(x=>x.Key).ToList();
        foreach(var group in months){
            var date=new DateTime(year,group.Key,1);
            var row=Pair(T(Date(date,"MMMM")),T(H(group.Sum(x=>x.Value)),14,Ink,true));
            row.Cursor=Cursors.Hand;row.Background=Brushes.Transparent;row.MouseLeftButtonUp+=(o,e)=>{page=0;SetPeriod(2,date);};
            Add(row,Gap(12));
        }
    }
    void Custom(){
        var a=Input(Date(from,"yyyy-MM-dd"));var b=Input(Date(to,"yyyy-MM-dd"));
        var error=T("",13,Dim);var body=Stack(false,T("Custom dates",22,Ink,true),Gap(18),T("From  ·  YYYY-MM-DD",13,Dim),Gap(5),a,Gap(12),T("Through  ·  YYYY-MM-DD",13,Dim),Gap(5),b,Gap(8),error,Gap(12));
        var w=Dialog(Win,"Date range",body);
        body.Children.Add(B("Apply dates",()=>{
            DateTime x,y;
            if(!Day(a,out x)||!Day(b,out y)||y<x){error.Text="Enter valid dates in chronological order.";return;}
            if((y-x).TotalDays>3660){error.Text="Choose up to ten years at a time.";return;}
            from=x;to=y;kind=4;w.Close();Rebuild();
        },true));w.ShowDialog();
    }
    static bool Day(TextBox t,out DateTime day){
        return DateTime.TryParseExact(t.Text.Trim(),"yyyy-MM-dd",en,DateTimeStyles.None,out day)&&day.Year>=1900&&day.Year<=9998;
    }
    void Goal(){
        var d=kind==0&&page!=2?from:DateTime.Today;
        var day=Input(Date(d,"yyyy-MM-dd"));var amount=Input(Editing.Goal(D,d).ToString());
        var repeat=new CheckBox {Content="Use as the default for other days",Foreground=Ink,FontSize=14};
        var error=T("",13,Dim);
        day.TextChanged+=(o,e)=>{DateTime date;if(Day(day,out date))amount.Text=Editing.Goal(D,date).ToString();};
        var body=Stack(false,T("Daily goal",23,Ink,true),Gap(16),T("Date  ·  YYYY-MM-DD",13,Dim),Gap(5),day,Gap(12),
            T("Minutes across all subjects  ·  0 turns off the goal",13,Dim),Gap(6),amount,Gap(16),repeat,Gap(8),error,Gap(10));
        var w=Dialog(Win,"Daily goal",body);
        body.Children.Add(B("Save goal",()=>{
            DateTime date;int value;
            if(!Day(day,out date)||!int.TryParse(amount.Text,out value)||value<0||value>1440){error.Text="Enter a date and 0–1440 minutes.";return;}
            var key=date.ToString("yyyy-MM-dd");double before,def=D.DefaultGoalMinutes;bool had=D.Goals.TryGetValue(key,out before);
            D.Goals[key]=value;if(repeat.IsChecked==true)D.DefaultGoalMinutes=value;
            if(!app.Save()){D.DefaultGoalMinutes=def;if(had)D.Goals[key]=before;else D.Goals.Remove(key);return;}
            w.Close();Rebuild();app.Paint();
        },true));w.ShowDialog();
    }
    static DateTime ParseTime(string text,DateTime original){
        if(text.Trim()==Date(original.ToLocalTime(),"yyyy-MM-dd HH:mm:ss"))return original;
        DateTime value;
        if(!DateTime.TryParseExact(text.Trim(),new[]{"yyyy-MM-dd HH:mm:ss","yyyy-MM-dd HH:mm"},en,DateTimeStyles.None,out value)||value.Year<1900)
            throw new ArgumentException("Use YYYY-MM-DD HH:mm for each time.");
        return Editing.LocalUtc(value);
    }
    void Edit(Session old){
        app.Pause();
        var draft=old==null?new Session {Subject=filter??D.Sessions.Select(x=>x.Subject).LastOrDefault()??"Study",Finished=true}:Editing.Copy(old);
        if(old==null){
            var day=End<DateTime.Today?End:DateTime.Today;
            var end=day==DateTime.Today?DateTime.UtcNow:day.AddHours(18).ToUniversalTime();
            draft.Spans.Add(new SpanEntry {StartUtc=end.AddMinutes(-30),EndUtc=end});
        }
        var name=Input(draft.Subject);name.MaxLength=100;
        var note=Input(draft.Notes??"");note.MaxLength=2000;
        var entries=Stack(false);var error=T("",13,Dim);error.TextWrapping=TextWrapping.Wrap;
        var body=Stack(false,T(old==null?"Add study time":"Edit session",24,Ink,true),Gap(15),T("Subject",13,Dim),Gap(5),name,Gap(15),
            T("Start and end in local time  ·  Gaps count as breaks",13,Dim),Gap(9),entries);
        var w=Dialog(Win,"Study session",body,590);
        var inputs=new List<Tuple<TextBox,TextBox,SpanEntry>>();
        Action<SpanEntry> add=span=>{
            var a=Input(Date(span.StartUtc.ToLocalTime(),"yyyy-MM-dd HH:mm:ss"));
            var b=Input(Date(span.EndUtc.ToLocalTime(),"yyyy-MM-dd HH:mm:ss"));
            a.Margin=b.Margin=new Thickness(0,0,8,0);
            var pair=Tuple.Create(a,b,span);inputs.Add(pair);
            Grid row=null;var remove=B("Remove",()=>{inputs.Remove(pair);entries.Children.Remove(row);},false,true);
            row=Pair(Columns(a,b),remove);row.Margin=new Thickness(0,0,0,7);entries.Children.Add(row);
        };
        foreach(var span in draft.Spans)add(span);
        body.Children.Add(Left(B("+  Add interval",()=>{
            try{
                var last=inputs.LastOrDefault();
                var start=last==null?DateTime.UtcNow.AddMinutes(-30):ParseTime(last.Item2.Text,last.Item3.EndUtc).AddMinutes(5);
                add(new SpanEntry {StartUtc=start,EndUtc=start.AddMinutes(25)});
            }catch(ArgumentException e){error.Text=e.Message;}
        })));
        body.Children.Add(Stack(false,Gap(15),T("Notes",13,Dim),Gap(5),note,Gap(12),error,Gap(12)));
        body.Children.Add(Pair(Left(B("Cancel",()=>w.Close(),false,true)),B("Save session",()=>{
            try{
                draft.Subject=name.Text.Trim();draft.Notes=note.Text;
                draft.Spans=inputs.Select(t=>new SpanEntry {StartUtc=ParseTime(t.Item1.Text,t.Item3.StartUtc),EndUtc=ParseTime(t.Item2.Text,t.Item3.EndUtc)}).OrderBy(s=>s.StartUtc).ToList();
                var issue=Editing.Validate(draft,D.Sessions);if(issue!=null){error.Text=issue;return;}
                var revision=new Revision {SessionId=draft.Id,Before=old==null?null:Editing.Copy(old),ChangedUtc=DateTime.UtcNow};
                double savedBase=D.FocusBase;
                if(old==null)D.Sessions.Add(draft);else{
                    if(old==app.Clock.Current&&D.Pomodoro)D.FocusBase=Math.Max(0,draft.Seconds-(old.Seconds-D.FocusBase));
                    Assign(old,draft);
                }
                D.Revisions.Add(revision);
                if(!app.Save()){
                    D.FocusBase=savedBase;D.Revisions.Remove(revision);if(old==null)D.Sessions.Remove(draft);else Assign(old,revision.Before);return;
                }
                if(filter!=null)filter=draft.Subject;
                w.Close();app.Build();
                if(!Reports.Split(new[]{draft},TimeZoneInfo.Local).Any(Match))OpenDay(draft.Spans.First().StartUtc.ToLocalTime().Date);
                else Rebuild();
            }catch(ArgumentException ex){error.Text=ex.Message;}
        },true)));
        w.ShowDialog();
    }
    static void Assign(Session target,Session source){target.Subject=source.Subject;target.Notes=source.Notes;target.Spans=source.Spans;}
    void Undo(){
        var revision=D.Revisions.LastOrDefault();if(revision==null)return;
        var current=D.Sessions.FirstOrDefault(x=>x.Id==revision.SessionId);
        if(current==null||!current.Finished){MessageBox.Show(Win,"Finish the open session before undoing its edit.");return;}
        if(revision.Before!=null){var issue=Editing.Validate(revision.Before,D.Sessions);if(issue!=null){MessageBox.Show(Win,issue);return;}}
        if(MessageBox.Show(Win,(revision.Before==null?"Remove the added session for ":"Restore the previous session for ")+current.Subject+"?","Undo last edit",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
        var i=D.Sessions.IndexOf(current);
        if(revision.Before==null)D.Sessions.RemoveAt(i);else D.Sessions[i]=Editing.RestoreContent(revision.Before,current);
        D.Revisions.Remove(revision);
        if(!app.Save()){if(revision.Before==null)D.Sessions.Insert(i,current);else D.Sessions[i]=current;D.Revisions.Add(revision);}
        filter=null;Rebuild();
    }
    void Export(){
        var dialog=new SaveFileDialog {Filter="CSV files|*.csv",FileName="study-"+Date(Start,"yyyy-MM-dd")+".csv"};
        if(dialog.ShowDialog(Win)!=true)return;
        try{
            Load();var lines=new List<string>{"Date,Subject,ActiveSeconds,Hours"};
            foreach(var group in rows.GroupBy(x=>new{x.Day,x.Subject}).OrderBy(x=>x.Key.Day)){
                double n=group.Sum(x=>x.Seconds);
                lines.Add(Date(group.Key.Day,"yyyy-MM-dd")+","+Reports.Csv(Reports.SafeCsvSubject(group.Key.Subject))+","+n.ToString("0.###",en)+","+(n/3600).ToString("0.######",en));
            }
            File.WriteAllLines(dialog.FileName,lines,new System.Text.UTF8Encoding(true));
        }catch(Exception e){MessageBox.Show(Win,e.Message,"Export failed");}
    }
    void Backup(){
        var dialog=new SaveFileDialog {Filter="JSON backup|*.json",FileName="study-backup-"+Date(DateTime.Now,"yyyy-MM-dd-HHmm")+".json"};
        if(dialog.ShowDialog(Win)!=true||!app.Save())return;
        try{File.Copy(app.Store.PathName,dialog.FileName,true);}catch(Exception e){MessageBox.Show(Win,e.Message,"Backup failed");}
    }
}
}
