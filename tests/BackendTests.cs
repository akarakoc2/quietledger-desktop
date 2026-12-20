using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using StudyTimer;

public static class BackendTests {
 static List<object> results=new List<object>(); static int failed; static string root;
 static DateTime U(int y,int m,int d,int h=0,int min=0,int sec=0){return new DateTime(y,m,d,h,min,sec,DateTimeKind.Utc);}
 static Session Session(params DateTime[] bounds){var s=new Session {Subject="Study",Finished=true};for(int i=0;i<bounds.Length;i+=2)s.Spans.Add(new SpanEntry {StartUtc=bounds[i],EndUtc=bounds[i+1]});return s;}
 static void Check(bool yes,string why){if(!yes)throw new Exception(why);}
 static void Equal(double actual,double expected,string why){Check(Math.Abs(actual-expected)<0.000001,why+": expected "+expected+", actual "+actual);}
 static string Fixture(string name){var dir=Path.Combine(root,"fixtures",name);Directory.CreateDirectory(dir);return Path.Combine(dir,"sessions.json");}
 static bool Usable(State state){return state!=null&&state.Sessions!=null&&state.Goals!=null&&state.Revisions!=null&&state.Sessions.All(s=>s!=null&&s.Spans!=null&&s.Spans.All(p=>p!=null&&p.EndUtc>=p.StartUtc));}
 static void Test(string name,Action action){try{action();results.Add(new {name=name,status="PASS",detail=""});Console.WriteLine("PASS "+name);}catch(Exception e){failed++;results.Add(new {name=name,status="FAIL",detail=e.GetType().Name+": "+e.Message});Console.WriteLine("FAIL "+name+": "+e.Message);}}
 static string ValidJson(){return new JavaScriptSerializer().Serialize(new State {Sessions=new List<Session>{Session(U(2024,1,2,10),U(2024,1,2,11))}});}
 static void InvalidPrimaryMustRecover(string name,string invalid){string path=Fixture(name);File.WriteAllText(path,invalid);File.WriteAllText(path+".bak",ValidJson());var store=new Store(path);Check(Usable(store.Data),"Store returned structurally unsafe state instead of recovering");Equal(store.Data.Sessions.Sum(x=>x.Seconds),3600,"recovered backup duration");Check(Directory.GetFiles(Path.GetDirectoryName(path),"*.damaged-*").Length>0,"damaged primary preserved");}
 [STAThread] public static int Main(string[] args){root=args.Length==0?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"results"):Path.GetFullPath(args[0]);Directory.CreateDirectory(root);
 var warsaw=TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
 Test("UTC split excludes breaks and conserves fractions",()=>{var s=Session(U(2024,1,1,23,30),U(2024,1,2,0,15).AddMilliseconds(250),U(2024,1,2,1),U(2024,1,2,1,30));var rows=Reports.Split(new[]{s},TimeZoneInfo.Utc);Equal(rows.Where(x=>x.Day==new DateTime(2024,1,1)).Sum(x=>x.Seconds),1800,"first date");Equal(rows.Where(x=>x.Day==new DateTime(2024,1,2)).Sum(x=>x.Seconds),2700.25,"second date");Equal(rows.Sum(x=>x.Seconds),s.Seconds,"conservation");});
 Test("Exact midnight end does not create extra day",()=>{var rows=Reports.Split(new[]{Session(U(2024,1,1,23),U(2024,1,2))},TimeZoneInfo.Utc);Check(rows.Count==1&&rows[0].Day==new DateTime(2024,1,1),"end must be exclusive");});
 Test("Spring DST day is 23 hours",()=>{var rows=Reports.Split(new[]{Session(U(2024,3,30,23),U(2024,3,31,22))},warsaw);Check(rows.Count==1&&rows[0].Day==new DateTime(2024,3,31),"single local spring day");Equal(rows[0].Seconds,23*3600,"23 hours");});
 Test("Fall DST day is 25 hours",()=>{var rows=Reports.Split(new[]{Session(U(2024,10,26,22),U(2024,10,27,23))},warsaw);Check(rows.Count==1&&rows[0].Day==new DateTime(2024,10,27),"single local fall day");Equal(rows[0].Seconds,25*3600,"25 hours");});
 Test("Repeated fall hour counts physical elapsed time",()=>{var rows=Reports.Split(new[]{Session(U(2024,10,27,0,30),U(2024,10,27,1,30))},warsaw);Equal(rows.Sum(x=>x.Seconds),3600,"not zero due to repeated wall clock");});
 Test("Leap year boundary is retained",()=>{var rows=Reports.Split(new[]{Session(U(2024,2,28,23),U(2024,3,1,1))},TimeZoneInfo.Utc);Check(rows.Count==3&&rows[1].Day==new DateTime(2024,2,29),"leap day missing");Equal(rows.Sum(x=>x.Seconds),26*3600,"leap total");});
 Test("Brazil historic midnight DST boundary",()=>{var zone=TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");var rows=Reports.Split(new[]{Session(U(2018,11,3,23),U(2018,11,4,5))},zone);Equal(rows.Sum(x=>x.Seconds),6*3600,"midnight DST conservation");Check(rows.All(x=>x.Seconds>0),"no nonpositive splits");});
 Test("Apia skipped civil date",()=>{var zone=TimeZoneInfo.FindSystemTimeZoneById("Samoa Standard Time");var rows=Reports.Split(new[]{Session(U(2011,12,29,8),U(2011,12,31,8))},zone);Equal(rows.Sum(x=>x.Seconds),48*3600,"skipped-date conservation");});
 Test("Subject and date aggregation keeps midnight share",()=>{var a=Session(U(2024,1,1,23),U(2024,1,2,2));var b=Session(U(2024,1,2,3),U(2024,1,2,4));b.Subject="Math";var rows=Reports.Split(new[]{a,b},TimeZoneInfo.Utc);Equal(rows.Where(x=>x.Subject=="Study"&&x.Day==new DateTime(2024,1,2)).Sum(x=>x.Seconds),7200,"filtered share");Equal(rows.Where(x=>x.Day==new DateTime(2024,1,2)).Sum(x=>x.Seconds),10800,"all subjects");});
 Test("Empty and zero-duration sessions add no activity",()=>{Check(Reports.Split(new[]{new Session(),Session(U(2024,1,1),U(2024,1,1))},warsaw).Count==0,"unexpected activity row");});
 Test("Unsorted intervals preserve sum and date allocations",()=>{var s=Session(U(2024,1,3,1),U(2024,1,3,2),U(2024,1,1,1),U(2024,1,1,2));Equal(Reports.Split(new[]{s},TimeZoneInfo.Utc).Sum(x=>x.Seconds),7200,"unsorted total");});
 Test("Weekly bounds across year start",()=>{var b=ReportForm.PeriodBounds(1,new DateTime(2023,1,1));Check(b[0]==new DateTime(2022,12,26)&&b[1]==new DateTime(2023,1,1),"Monday-based cross-year week");});
 Test("Month and year bounds include leap day",()=>{Check(ReportForm.PeriodBounds(2,new DateTime(2024,2,1))[1]==new DateTime(2024,2,29),"leap month");Check(ReportForm.PeriodBounds(3,new DateTime(2024,2,1))[1]==new DateTime(2024,12,31),"year end");});
 Test("Editing allows adjacent sessions",()=>{var a=Session(U(2024,1,1,10),U(2024,1,1,11));var b=Session(U(2024,1,1,11),U(2024,1,1,12));Check(Editing.Validate(b,new[]{a})==null,"adjacent endpoint incorrectly overlaps");});
 Test("Editing rejects one-second overlap",()=>{var a=Session(U(2024,1,1,10),U(2024,1,1,11));var b=Session(U(2024,1,1,10,59,59),U(2024,1,1,12));Check(Editing.Validate(b,new[]{a})!=null,"overlap permitted");});
 Test("Editing allows interval inside another session break",()=>{var a=Session(U(2024,1,1,10),U(2024,1,1,11),U(2024,1,1,12),U(2024,1,1,13));var b=Session(U(2024,1,1,11),U(2024,1,1,12));Check(Editing.Validate(b,new[]{a})==null,"break incorrectly counted");});
 Test("Editing rejects internal overlap and reversed time",()=>{Check(Editing.Validate(Session(U(2024,1,1,10),U(2024,1,1,12),U(2024,1,1,11),U(2024,1,1,13)),new Session[0])!=null,"internal overlap");Check(Editing.Validate(Session(U(2024,1,1,11),U(2024,1,1,10)),new Session[0])!=null,"negative duration");});
 Test("Editing rejects blank subject and empty intervals",()=>{var a=Session(U(2024,1,1,10),U(2024,1,1,11));a.Subject="  ";Check(Editing.Validate(a,new Session[0])!=null,"blank subject");Check(Editing.Validate(new Session(),new Session[0])!=null,"empty interval list");});
 Test("Editing rejects clearly future session",()=>{var a=Session(DateTime.UtcNow.AddHours(1),DateTime.UtcNow.AddHours(2));Check(Editing.Validate(a,new Session[0])!=null,"future end accepted");});
 Test("Editing clone cannot modify saved intervals",()=>{var a=Session(U(2024,1,1,10),U(2024,1,1,11));var b=Editing.Copy(a);b.Spans[0].EndUtc=b.Spans[0].EndUtc.AddHours(1);Equal(a.Seconds,3600,"original mutated");});
 Test("Dated goal and explicit zero override default",()=>{var state=new State {DefaultGoalMinutes=120};state.Goals["2024-01-02"]=0;state.Goals["2024-01-03"]=90;Equal(Editing.Goal(state,new DateTime(2024,1,1)),120,"default");Equal(Editing.Goal(state,new DateTime(2024,1,2)),0,"zero override");Equal(Editing.Goal(state,new DateTime(2024,1,3)),90,"specific override");});
 Test("Heatmap fixed hour boundaries",()=>{double[] seconds={0,.1,3599,3600,7199,7200,14399,14400};int[] bins={0,1,1,2,2,3,3,4};for(int i=0;i<seconds.Length;i++)Check(ActivityGrid.Shade(seconds[i])==bins[i],"incorrect bin at "+seconds[i]);});
 Test("Duration and CSV edge formatting",()=>{Check(Reports.Duration(90061)=="25:01:01","long duration wraps");Check(Reports.Csv("a,\"b\"\nc")=="\"a,\"\"b\"\"\nc\"","CSV quote/newline escaping");});
 Test("Store roundtrip retains goals, notes, revisions, milliseconds",()=>{string path=Fixture("roundtrip");var store=new Store(path);var session=Session(U(2024,1,1,10),U(2024,1,1,11).AddMilliseconds(123));session.Subject="Çalışma 数学";session.Notes="line one\n\"line two\"";store.Data.Sessions.Add(session);store.Data.Goals["2024-01-01"]=90;store.Data.Revisions.Add(new Revision {SessionId=session.Id,Before=Editing.Copy(session),ChangedUtc=U(2024,1,2)});store.Save();var loaded=new Store(path);Equal(loaded.Data.Sessions[0].Seconds,3600.123,"precision");Check(loaded.Data.Sessions[0].Notes==session.Notes&&loaded.Data.Revisions.Count==1&&loaded.Data.Goals.Count==1,"metadata roundtrip");});
 Test("Store recovers syntactically broken primary",()=>InvalidPrimaryMustRecover("broken","{not json"));
 Test("Store recovers null Goals",()=>InvalidPrimaryMustRecover("null-goals","{\"Sessions\":[],\"Goals\":null}"));
 Test("Store recovers null Revisions",()=>InvalidPrimaryMustRecover("null-revisions","{\"Sessions\":[],\"Revisions\":null}"));
 Test("Store recovers null session",()=>InvalidPrimaryMustRecover("null-session","{\"Sessions\":[null]}"));
 Test("Store recovers null intervals",()=>InvalidPrimaryMustRecover("null-spans","{\"Sessions\":[{\"Spans\":null}]}"));
 Test("Store recovers null individual interval",()=>InvalidPrimaryMustRecover("null-span","{\"Sessions\":[{\"Spans\":[null]}]}"));
 Test("Store rejects unusable backup instead of returning it",()=>{string path=Fixture("null-backup");File.WriteAllText(path,"broken");File.WriteAllText(path+".bak","null");bool refused=false;try{new Store(path);}catch(InvalidOperationException){refused=true;}catch(ArgumentException){refused=true;}catch(InvalidDataException){refused=true;}Check(refused,"both corrupt files must fail closed, not silently reset history");Check(File.ReadAllText(path)=="broken"&&File.ReadAllText(path+".bak")=="null","failed load changed original files");});
 Test("Store rejects structurally invalid backup",()=>{string path=Fixture("unsafe-backup");File.WriteAllText(path,"broken");File.WriteAllText(path+".bak","{\"Sessions\":[{\"Spans\":null}]}");bool refused=false;try{new Store(path);}catch(InvalidDataException){refused=true;}catch(InvalidOperationException){refused=true;}Check(refused,"unsafe backup must fail closed");});
 Test("Store recovers reversed interval from backup",()=>{var invalid=new State();invalid.Sessions.Add(Session(U(2024,1,1,11),U(2024,1,1,10)));InvalidPrimaryMustRecover("reversed-span",new JavaScriptSerializer().Serialize(invalid));});
 Test("Store restores valid backup when primary missing",()=>{string path=Fixture("missing-primary");File.WriteAllText(path+".bak",ValidJson());var loaded=new Store(path);Equal(loaded.Data.Sessions.Sum(s=>s.Seconds),3600,"missing primary ignored backup");});
 Test("Repeated recovery cannot collide on damaged-copy name",()=>{string path=Fixture("repeat-recovery");File.WriteAllText(path,"broken");File.WriteAllText(path+".bak",ValidJson());new Store(path);new Store(path);});
 Test("Save after recovery preserves usable backup",()=>{string path=Fixture("recovery-save");File.WriteAllText(path,"broken");File.WriteAllText(path+".bak",ValidJson());var loaded=new Store(path);loaded.Save();var backup=new JavaScriptSerializer().Deserialize<State>(File.ReadAllText(path+".bak"));Check(Usable(backup),"save replaced good backup with damaged primary");});
 Test("Legacy missing optional fields gets defaults",()=>{string path=Fixture("legacy");File.WriteAllText(path,"{\"Sessions\":[]}");Check(Usable(new Store(path).Data),"legacy defaults missing");});
 Test("Undo preserves completed lifecycle",()=>{var before=Session(U(2024,1,1,10),U(2024,1,1,11));before.Finished=false;var current=Editing.Copy(before);current.Finished=true;current.Subject="Math";var restored=Editing.RestoreContent(before,current);Check(restored.Finished&&restored.Subject=="Study","undo reopened finished session or lost old subject");});
 Test("Summary averages include idle elapsed days",()=>{var rows=new[]{new DayTotal {Day=U(2024,1,1),Seconds=3600},new DayTotal {Day=U(2024,1,1),Seconds=1800},new DayTotal {Day=U(2024,1,3),Seconds=1800},new DayTotal {Day=U(2023,12,31),Seconds=999}};var summary=Reports.Summarize(rows,U(2024,1,1),U(2024,1,7),U(2024,1,4));Equal(summary.TotalSeconds,7200,"inclusive filtering");Equal(summary.AverageCalendarSeconds,1800,"elapsed average");Equal(summary.AverageStudySeconds,3600,"distinct study days");Check(summary.CalendarDays==7&&summary.ElapsedDays==4,"calendar counts");});
 Test("Empty future summary has finite zero averages",()=>{var summary=Reports.Summarize(new DayTotal[0],U(2024,2,1),U(2024,2,29),U(2024,1,1));Equal(summary.AverageCalendarSeconds,0,"future average");Equal(summary.AverageStudySeconds,0,"empty average");Check(summary.CalendarDays==29&&summary.ElapsedDays==0,"future leap range");});
 Test("Reversed summary range rejected",()=>{bool refused=false;try{Reports.Summarize(new DayTotal[0],U(2024,2,1),U(2024,1,1),U(2024,1,1));}catch(ArgumentException){refused=true;}Check(refused,"invalid date range accepted");});
 Test("Notes-only edit preserves both repeated DST instants",()=>{foreach(var utc in new[]{U(2024,10,27,0,30),U(2024,10,27,1,30)}){var local=TimeZoneInfo.ConvertTimeFromUtc(utc,warsaw);Check(Editing.PreserveOrConvertLocal(local,utc,warsaw)==utc,"original offset lost");}});
 Test("Changed ambiguous local time rejected",()=>{bool refused=false;try{Editing.PreserveOrConvertLocal(new DateTime(2024,10,27,2,45,0),U(2024,10,27,0,30),warsaw);}catch(ArgumentException){refused=true;}Check(refused,"ambiguous edit guessed an offset");});
 Test("Normal local time edit converts correctly",()=>{Equal((Editing.PreserveOrConvertLocal(new DateTime(2024,1,1,12,0,0),U(2024,1,1,10),warsaw)-U(2024,1,1,11)).TotalSeconds,0,"winter offset");});
 Test("CSV subjects neutralize formula prefixes and leading whitespace",()=>{foreach(var name in new[]{"=1+1"," +1","\t=1","@SUM(A1)","-2"})Check(Reports.SafeCsvSubject(name).StartsWith("'"),"unsafe spreadsheet subject");Check(Reports.SafeCsvSubject("Math")=="Math","normal subject modified");});
 Test("Pomodoro caps a late tick and carries excess into rest",()=>{
    var clock=new StudyClock(new State {Pomodoro=true,FocusMinutes=1});
    clock.Start("History",U(2024,1,1));
    for(int i=0;i<59;i++)clock.Advance(1);
    clock.Advance(2.5);
    Equal(clock.Studied,60,"study capped");Equal(clock.Left,298.5,"rest countdown");
    Check(clock.Resting&&clock.Running,"automatic break");
    clock.Pause();clock.Advance(3);Equal(clock.Left,298.5,"paused break");
    clock.Start("",U(2024,1,1,1));for(int i=0;i<310;i++)clock.Advance(1);
    Check(!clock.Running&&!clock.Resting,"focus must wait for user");
    Equal(clock.Studied,60,"break excluded");Check(clock.Current.Spans.Count==1,"no rest spans");
 });
 Test("Every fourth Pomodoro uses a long break",()=>{
    var clock=new StudyClock(new State {Pomodoro=true,FocusMinutes=1,ShortMinutes=2,LongMinutes=12});
    for(int i=1;i<=5;i++){
        clock.Start("Physics",U(2024,1,1,i));
        for(int tick=0;tick<12;tick++)clock.Advance(5);
        Equal(clock.Left,i==4?720:120,"break length");clock.SkipBreak();
        Check(!clock.Running&&!clock.Resting,"skip returns to ready");
    }
    clock.Finish();Equal(clock.Data.Sessions.Single().Seconds,300,"five focus blocks");
    Check(clock.Current==null&&clock.Data.Rounds==0&&clock.Data.Sessions.Single().Finished,"finish resets cycle");
 });
 Test("Undo finish after restart restores the fourth focus without duplicating time",()=>{
    var file=Fixture("undo-focus");var store=new Store(file);
    var c=new StudyClock(store.Data);c.SetMode(true);
    for(int round=0;round<3;round++){
        c.Start("Physics",U(2024,1,1,round));
        for(int i=0;i<300;i++)c.Advance(5);
        c.SkipBreak();
    }
    c.Start("Physics",U(2024,1,1,4));c.Advance(3);c.Finish();store.Save();
    c=new StudyClock(new Store(file).Data);
    var session=c.Data.Sessions.Single();
    Check(session.CompletedRounds==3&&session.Finished&&c.Data.Rounds==0,"history survives reset");
    Check(c.UndoFinish()&&!c.Running&&!session.Finished&&c.Current==session,"same session paused");
    Check(c.Data.Rounds==3&&!c.UndoFinish(),"undo exactly once");
    Equal(c.Left,1497,"partial focus restored");Equal(c.Studied,4503,"time unchanged");
    c.Start("",U(2024,1,1,5));for(int i=0;i<1497;i++)c.Advance(1);
    Check(c.Resting&&session.CompletedRounds==4,"completed fourth round");
    Equal(c.Left,900,"long break");Equal(c.Data.Sessions.Single().Seconds,6000,"exactly four rounds");
 });
 Test("Undo finish during a break restores its remaining time",()=>{
    var c=new StudyClock(new State {Pomodoro=true,FocusMinutes=1});
    c.Start("Reading",U(2024,1,1));for(int i=0;i<65;i++)c.Advance(1);
    c.Finish();Check(c.UndoFinish()&&c.Resting&&!c.Running,"paused break");
    Equal(c.Left,295,"break restored");Equal(c.Studied,60,"rest excluded");
 });
 Test("Starting a new session expires Undo finish and leaves the previous session intact",()=>{
    var c=new StudyClock(new State {Pomodoro=true});
    c.Start("Math",U(2024,1,1));c.Advance(2);c.Finish();
    Check(c.CanUndoFinish,"undo available");c.Start("History",U(2024,1,1,1));
    Check(!c.UndoFinish()&&c.Data.LastFinish==null&&c.Data.Sessions.First().Finished,"undo expired");
 });
 Test("Legacy open session keeps its rounds through edits and mode changes",()=>{
    var s=Session(U(2024,1,1),U(2024,1,1,1,15));s.Finished=false;
    var c=new StudyClock(new State {Pomodoro=true,Rounds=3,FocusBase=4500,Sessions={s}});
    Equal(c.Left,1500,"fourth round ready");c.SetMode(false);c.Finish();
    Check(s.CompletedRounds==3&&c.CanUndoFinish,"keep history after mode switch");
    var before=Editing.Copy(s);before.CompletedRounds=0;
    Check(Editing.RestoreContent(before,s).CompletedRounds==3,"undo edit preserves rounds");
 });
 Test("Continue session on a stopwatch after restart counts only new time",()=>{
    var file=Fixture("continue-stopwatch");var store=new Store(file);
    var c=new StudyClock(store.Data);c.Start("Reading",U(2024,1,1));c.Advance(4);c.Finish();store.Save();
    c=new StudyClock(new Store(file).Data);
    var saved=c.LastSession;
    Check(saved!=null&&c.ContinueSession(U(2024,1,2))&&c.Running&&c.Current==saved,"same session running");
    Check(!c.ContinueSession(U(2024,1,2)),"cannot start twice");
    c.Advance(3);c.Pause();Equal(c.Studied,7,"overnight gap excluded");
    Check(c.Data.Sessions.Single().Spans.Count==2,"exactly two intervals");
 });
 Test("Continue Pomodoro resumes an unfinished focus after a mode switch",()=>{
    var c=new StudyClock(new State {Pomodoro=true,FocusMinutes=1});
    c.Start("Math",U(2024,1,1));c.Advance(4);c.Finish();
    c.SetMode(false);Check(!c.CanUndoFinish,"do not mix modes");c.SetMode(true);
    Check(c.ContinueSession(U(2024,1,2))&&c.Running,"continued");
    Equal(c.Left,56,"remaining time intact");c.Advance(3);Equal(c.Studied,7,"gap excluded");
 });
 Test("Continue a finished break without recording the gap or rest",()=>{
    var c=new StudyClock(new State {Pomodoro=true,FocusMinutes=1});
    c.Start("Math",U(2024,1,1));for(int i=0;i<64;i++)c.Advance(1);c.Finish();
    Check(c.ContinueSession(U(2024,1,2))&&c.Resting&&c.Running,"break resumed");
    c.Advance(3);Equal(c.Left,293,"break time");Equal(c.Studied,60,"study unchanged");
    Check(c.Current.Spans.Count==1,"no new focus interval");
 });
 Test("Open session recovers cycle position from completed rounds and retains it across modes",()=>{
    var s=Session(U(2024,1,1),U(2024,1,1,1,15));s.Finished=false;s.CompletedRounds=3;
    var c=new StudyClock(new State {Pomodoro=true,FocusBase=4500,Sessions={s}});
    Check(c.Data.Rounds==3&&c.Left==1500,"fourth round ready");
    c.SetMode(false);c.SetMode(true);Check(c.Data.Rounds==3,"cycle preserved");
    c.Finish();Check(c.ContinueSession(U(2024,1,2))&&c.Data.Rounds==3,"continued fourth focus");
    for(int i=0;i<300;i++)c.Advance(5);
    Equal(c.Left,900,"long break after fourth round");
 });
 Test("Undo finish refuses incompatible settings or missing session",()=>{
    var c=new StudyClock(new State {Pomodoro=true});
    c.Start("Math",U(2024,1,1));c.Advance(2);c.Finish();
    c.Data.FocusMinutes=15;Check(!c.UndoFinish(),"settings changed");
    c.Data.FocusMinutes=25;c.Data.Sessions.Clear();Check(!c.UndoFinish(),"missing session");
 });
 Test("Pomodoro restart preserves paused focus and break",()=>{
    string path=Fixture("pomodoro");
    var store=new Store(path);store.Data.FocusMinutes=1;
    var c=new StudyClock(store.Data);c.SetMode(true);c.Start("Math",U(2024,2,1));c.Advance(4);store.Save();
    store=new Store(path);c=new StudyClock(store.Data);Check(!c.Running,"reopened paused");Equal(c.Left,56,"remaining focus");
    c.Start("",U(2024,2,1,1));for(int i=0;i<60;i++)c.Advance(1);store.Save();
    c=new StudyClock(new Store(path).Data);Check(!c.Running&&c.Resting,"reopened paused break");Equal(c.Left,296,"remaining rest");
    c.Finish();Equal(c.Data.Sessions.Single().Seconds,60,"finish on break");
 });
 Test("Switching from stopwatch preserves existing work",()=>{
    var c=new StudyClock(new State());c.Start("Study",U(2024,1,1));c.Advance(4);c.SetMode(true);
    Check(!c.Data.Pomodoro,"running mode locked");c.Pause();c.SetMode(true);Equal(c.Left,1500,"new round");
    c.Start("",U(2024,1,1,2));c.Advance(3);c.Pause();c.Advance(2);Equal(c.Left,1497,"paused time");
    c.SetMode(false);c.Finish();Equal(c.Data.Sessions.Single().Seconds,7,"active time only");
 });
 Test("Inactivity pauses without adding sleep or completing a round",()=>{
    var c=new StudyClock(new State {Pomodoro=true});c.Start("Study",U(2024,1,1));
    c.Advance(2);c.Advance(1800);Equal(c.Studied,2,"exclude sleep");Check(!c.Running&&!c.Resting,"sleep paused");
 });
 Test("CSV blocks invisible prefix and full-width formula characters",()=>{
    foreach(var value in new[]{"\uFEFF=1","\u200b+1","  \t@a","＝2","＠a","＋1","－1"})
        Check(Reports.SafeCsvSubject(value)=="'"+value,"formula prefix escaped incorrectly");
 });
 Test("Oversized journal fails without replacing it with a stale backup",()=>{
    string path=Fixture("oversize");
    using(var file=File.Create(path))file.SetLength(Store.MaxBytes+1);
    var backup=ValidJson();File.WriteAllText(path+".bak",backup);
    bool blocked=false;
    try{new Store(path);}catch(IOException){blocked=true;}
    Check(blocked&&new FileInfo(path).Length==Store.MaxBytes+1&&File.ReadAllText(path+".bak")==backup,"files must be preserved");
 });
 var report=new {passed=results.Count-failed,failed=failed,total=results.Count,cases=results};File.WriteAllText(Path.Combine(root,"results.json"),new JavaScriptSerializer().Serialize(report));File.WriteAllText(Path.Combine(root,"summary.txt"),"Passed: "+(results.Count-failed)+"\nFailed: "+failed+"\nTotal: "+results.Count+"\nSee results.json for individual cases.\n");Console.WriteLine("RESULT "+(results.Count-failed)+" passed, "+failed+" failed");return failed==0?0:1;
 }
}
