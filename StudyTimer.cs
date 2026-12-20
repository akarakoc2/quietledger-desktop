using System;
using System.Collections.Generic;
using System.Diagnostics;

using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;

using Microsoft.Win32;


namespace StudyTimer {
public class SpanEntry { public DateTime StartUtc {get;set;} public DateTime EndUtc {get;set;} }
public class Session {
 public string Id {get;set;} public string Subject {get;set;} public string Notes {get;set;}
 public int CompletedRounds {get;set;}
 public bool Finished {get;set;} public List<SpanEntry> Spans {get;set;}
 public Session() { Id=Guid.NewGuid().ToString(); Subject="Study"; Notes=""; Spans=new List<SpanEntry>(); }
 public double Seconds {get { return Spans.Sum(s=>Math.Max(0,(s.EndUtc-s.StartUtc).TotalSeconds)); }}
}
// A finish can be reversed without copying or appending any study intervals.
public class FinishedCycle {
 public string SessionId {get;set;}
 public bool Stopwatch {get;set;}
 public int Rounds {get;set;}
 public double FocusElapsed {get;set;}
 public double RestSeconds {get;set;}
 public int FocusMinutes {get;set;}
 public int ShortMinutes {get;set;}
 public int LongMinutes {get;set;}
}
public class State {
 public FinishedCycle LastFinish {get;set;}
 public bool Pomodoro {get;set;}
 public int FocusMinutes {get;set;}
 public int ShortMinutes {get;set;}
 public int LongMinutes {get;set;}
 public int Rounds {get;set;}
 public double FocusBase {get;set;}
 public double RestSeconds {get;set;}
 public List<Session> Sessions {get;set;} public int X {get;set;} public int Y {get;set;} public bool Pinned {get;set;} public bool Compact {get;set;} public bool DarkMode {get;set;} public Dictionary<string,double> Goals {get;set;} public double DefaultGoalMinutes {get;set;} public List<Revision> Revisions {get;set;}
 public State() { FocusMinutes=25; ShortMinutes=5; LongMinutes=15; Sessions=new List<Session>(); X=-1; Y=-1; Pinned=true; Goals=new Dictionary<string,double>(); Revisions=new List<Revision>(); }
}
public class Store {
 public const int MaxBytes=32*1024*1024;
 public State Data;
 public string PathName;
 bool recovered;
 readonly JavaScriptSerializer json=new JavaScriptSerializer {MaxJsonLength=MaxBytes,RecursionLimit=32};
 public Store(string path){PathName=System.IO.Path.GetFullPath(path);Data=new State();if(File.Exists(PathName)){try{Data=Read(PathName);return;}catch(InvalidDataException){if(!File.Exists(PathName+".bak"))throw;Data=Read(PathName+".bak");File.Copy(PathName,PathName+".damaged-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff")+"-"+Guid.NewGuid().ToString("N"));recovered=true;}}else if(File.Exists(PathName+".bak")){Data=Read(PathName+".bak");recovered=true;}}
 State Read(string path){
    State state;
    using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
        // A size limit must never cause an older backup to silently replace a large journal.
        if(file.Length>MaxBytes)throw new IOException("Journal exceeds the 32 MiB limit. The file has been left intact.");
        using(var reader=new StreamReader(file,Encoding.UTF8,true)){
            try{state=json.Deserialize<State>(reader.ReadToEnd());}catch(ArgumentException ex){throw new InvalidDataException("The study data is not valid JSON.",ex);}catch(InvalidOperationException ex){throw new InvalidDataException("The study data could not be read.",ex);}
        }
    }
    Validate(state);return state;
 }
 public static void Validate(State state){if(state==null||state.Sessions==null||state.Goals==null||state.Revisions==null)throw new InvalidDataException("Study data is missing a required collection.");var ids=new HashSet<string>();foreach(var session in state.Sessions){ValidateSession(session);if(!ids.Add(session.Id))throw new InvalidDataException("Duplicate session identifier.");}if(!ValidGoal(state.DefaultGoalMinutes)||state.Goals.Any(x=>!ValidGoal(x.Value)))throw new InvalidDataException("Invalid study goal.");foreach(var revision in state.Revisions){if(revision==null||string.IsNullOrWhiteSpace(revision.SessionId))throw new InvalidDataException("Invalid session revision.");if(revision.Before!=null)ValidateSession(revision.Before);}}
 static bool ValidGoal(double minutes){return !double.IsNaN(minutes)&&!double.IsInfinity(minutes)&&minutes>=0&&minutes<=1440;}
 static void ValidateSession(Session session){if(session==null||string.IsNullOrWhiteSpace(session.Id)||string.IsNullOrWhiteSpace(session.Subject)||session.Spans==null)throw new InvalidDataException("Invalid saved session.");foreach(var span in session.Spans)if(span==null||span.EndUtc<span.StartUtc)throw new InvalidDataException("Invalid saved study interval.");}
 public void Save(){
    Validate(Data);
    string text=json.Serialize(Data);
    if(Encoding.UTF8.GetByteCount(text)+3>MaxBytes)throw new IOException("Journal exceeds the 32 MiB limit.");
    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PathName));
    string temp=PathName+"."+Guid.NewGuid().ToString("N")+".tmp";
    using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
    using(var writer=new StreamWriter(stream,Encoding.UTF8))writer.Write(text);
    try{
        if(File.Exists(PathName))File.Replace(temp,PathName,recovered?null:PathName+".bak");
        else File.Move(temp,PathName);
        recovered=false;
    }finally{if(File.Exists(temp))File.Delete(temp);}
 }
}

public class DayTotal { public DateTime Day; public string Subject; public double Seconds; }
public class StudySummary {public double TotalSeconds;public int CalendarDays,ElapsedDays,StudyDays;public double AverageCalendarSeconds {get{return ElapsedDays==0?0:TotalSeconds/ElapsedDays;}}public double AverageStudySeconds {get{return StudyDays==0?0:TotalSeconds/StudyDays;}}}
public static class Reports {
 public static StudySummary Summarize(IEnumerable<DayTotal> entries,DateTime start,DateTime end,DateTime today){start=start.Date;end=end.Date;today=today.Date;if(end<start)throw new ArgumentException("End date must not precede start date.");var rows=entries.Where(x=>x.Day.Date>=start&&x.Day.Date<=end).ToList();return new StudySummary {TotalSeconds=rows.Sum(x=>x.Seconds),CalendarDays=(end-start).Days+1,ElapsedDays=start>today?0:((end<today?end:today)-start).Days+1,StudyDays=rows.Where(x=>x.Seconds>0).Select(x=>x.Day.Date).Distinct().Count()};}

 public static List<DayTotal> Split(IEnumerable<Session> sessions,TimeZoneInfo zone) {
  var rows=new List<DayTotal>();
  foreach(var session in sessions) foreach(var span in session.Spans) {
   var cursor=DateTime.SpecifyKind(span.StartUtc,DateTimeKind.Utc); var end=DateTime.SpecifyKind(span.EndUtc,DateTimeKind.Utc);
   while(cursor<end) { var local=TimeZoneInfo.ConvertTimeFromUtc(cursor,zone); var boundary=NextMidnightUtc(local.Date,zone); var stop=end<boundary?end:boundary;
    rows.Add(new DayTotal {Day=local.Date,Subject=session.Subject,Seconds=(stop-cursor).TotalSeconds}); cursor=stop;
   }
  }
  return rows;
 }
 public static DateTime NextMidnightUtc(DateTime localDate,TimeZoneInfo zone){var next=DateTime.SpecifyKind(localDate.AddDays(1),DateTimeKind.Unspecified);while(zone.IsInvalidTime(next))next=next.AddMinutes(1);if(zone.IsAmbiguousTime(next))return DateTime.SpecifyKind(next-zone.GetAmbiguousTimeOffsets(next).Max(),DateTimeKind.Utc);return TimeZoneInfo.ConvertTimeToUtc(next,zone);}
 public static string Duration(double seconds) { var t=TimeSpan.FromSeconds(Math.Max(0,seconds)); return ((int)t.TotalHours).ToString("00")+":"+t.Minutes.ToString("00")+":"+t.Seconds.ToString("00"); }
 public static string SafeCsvSubject(string value){
    if(string.IsNullOrEmpty(value))return "";
    foreach(char c in value){
        if(char.IsControl(c))return "'"+value;
        if(char.IsWhiteSpace(c)||char.GetUnicodeCategory(c)==UnicodeCategory.Format)continue;
        if("=+-@＝＋－＠".IndexOf(c)>=0)return "'"+value;
        break;
    }
    return value;
 }
 public static string Csv(string value) {return "\""+(value??"").Replace("\"","\"\"")+"\"";}
}
public class Revision { public string SessionId {get;set;} public Session Before {get;set;} public DateTime ChangedUtc {get;set;} }
public static class Editing {
 public static Session RestoreContent(Session before,Session current){
    var restored=Copy(before);
    if(current!=null){restored.Finished=current.Finished;restored.CompletedRounds=current.CompletedRounds;}
    return restored;
 }
 public static Session Copy(Session s){return new Session {Id=s.Id,Subject=s.Subject,Notes=s.Notes,Finished=s.Finished,CompletedRounds=s.CompletedRounds,Spans=s.Spans.Select(x=>new SpanEntry {StartUtc=x.StartUtc,EndUtc=x.EndUtc}).ToList()};}
 public static string Validate(Session candidate,IEnumerable<Session> existing){
  if(string.IsNullOrWhiteSpace(candidate.Subject))return "Enter a subject.";
  if(candidate.Spans.Count==0)return "Add at least one study interval.";
  var ordered=candidate.Spans.OrderBy(x=>x.StartUtc).ToList();
  for(int i=0;i<ordered.Count;i++){var a=ordered[i];if(a.EndUtc<=a.StartUtc)return "Each end time must be after its start time.";if(a.EndUtc>DateTime.UtcNow.AddMinutes(1))return "Study time cannot end in the future.";if(i>0&&a.StartUtc<ordered[i-1].EndUtc)return "Study intervals overlap. Keep breaks between separate intervals.";}
  foreach(var other in existing.Where(x=>x.Id!=candidate.Id))foreach(var a in candidate.Spans)foreach(var b in other.Spans)if(a.StartUtc<b.EndUtc&&a.EndUtc>b.StartUtc)return "This overlaps another session ("+other.Subject+"). Adjust the times to avoid counting time twice.";
  return null;
 }
 public static DateTime PreserveOrConvertLocal(DateTime value,DateTime originalUtc,TimeZoneInfo zone){if(value==TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(originalUtc,DateTimeKind.Utc),zone))return originalUtc;return LocalUtc(value,zone);}
 public static DateTime LocalUtc(DateTime value){return LocalUtc(value,TimeZoneInfo.Local);}
 public static DateTime LocalUtc(DateTime value,TimeZoneInfo zone){value=DateTime.SpecifyKind(value,DateTimeKind.Unspecified);if(zone.IsInvalidTime(value))throw new ArgumentException("That local time does not exist because of daylight saving. Choose another time.");if(zone.IsAmbiguousTime(value))throw new ArgumentException("That time occurs twice during daylight saving. Choose an unambiguous time outside the repeated hour.");return TimeZoneInfo.ConvertTimeToUtc(value,zone);}
 public static double Goal(State state,DateTime date){double minutes;return state.Goals.TryGetValue(date.ToString("yyyy-MM-dd"),out minutes)?minutes:state.DefaultGoalMinutes;}
 public static string Human(double seconds){if(seconds>0&&seconds<60)return ((int)seconds)+"s";int minutes=(int)Math.Floor(Math.Max(0,seconds)/60);return minutes>=60?(minutes/60)+"h "+(minutes%60).ToString("00")+"m":minutes+"m";}
}
public static class ReportForm { public static DateTime[] PeriodBounds(int kind,DateTime anchor){var a=anchor.Date;var b=a;if(kind==1){a=a.AddDays(-((7+(int)a.DayOfWeek-1)%7));b=a.AddDays(6);}if(kind==2){a=new DateTime(a.Year,a.Month,1);b=a.AddMonths(1).AddDays(-1);}if(kind==3){a=new DateTime(a.Year,1,1);b=a.AddYears(1).AddDays(-1);}return new[]{a,b};}
}
public static class ActivityGrid { public static int Shade(double seconds){return seconds<=0?0:seconds<3600?1:seconds<7200?2:seconds<14400?3:4;}
}

// Elapsed time is measured by Stopwatch in the host. A tick can complete one phase
// only. Waiting after a break never starts another study interval automatically.
public class StudyClock {
    public readonly State Data;
    public Session Current {get; private set;}
    public bool Running {get; private set;}
    public bool Resting {get {return Data.Pomodoro && Data.RestSeconds>0;}}
    public double Studied {get {return Current==null ? 0 : Current.Seconds;}}
    public double Left {get {return Resting ? Data.RestSeconds : Math.Max(0, Data.FocusMinutes*60 - (Studied-Data.FocusBase));}}
    public int RestLength {get {return Data.Rounds%4==0 ? Data.LongMinutes : Data.ShortMinutes;}}
    public string Phase {get {return !Data.Pomodoro ? "Stopwatch" : Resting ? (Data.Rounds%4==0 ? "Long break" : "Short break") : "Focus";}}
    public string Signal;
    SpanEntry active;

    public StudyClock(State data) {
        Data=data;
        Current=data.Sessions.LastOrDefault(x=>!x.Finished);
        if(data.FocusMinutes<1 || data.FocusMinutes>180)data.FocusMinutes=25;
        if(data.ShortMinutes<1 || data.ShortMinutes>90)data.ShortMinutes=5;
        if(data.LongMinutes<1 || data.LongMinutes>90)data.LongMinutes=15;
        if(Current==null || !data.Pomodoro) ResetCycle();
        else {
            Current.CompletedRounds=Math.Max(Current.CompletedRounds,data.Rounds);
            data.Rounds=Current.CompletedRounds;
        }
        data.FocusBase=Math.Min(Studied,Math.Max(0,data.FocusBase));
        data.RestSeconds=Math.Min(RestLength*60,Math.Max(0,data.RestSeconds));
        if(Left<=0) data.FocusBase=Studied;
    }
    public void ResetCycle(){
        Data.Rounds=0; Data.FocusBase=Studied; Data.RestSeconds=0;
    }
    public void SetMode(bool pomodoro){
        if(Running || Data.Pomodoro==pomodoro)return;
        Data.Pomodoro=pomodoro;
        ResetCycle();
        if(pomodoro && Current!=null)Data.Rounds=Current.CompletedRounds;
    }
    public void Start(string subject, DateTime now){
        if(Running)return;
        if(!Resting){
            if(Current==null){
                if(string.IsNullOrWhiteSpace(subject))throw new ArgumentException("Enter a subject first.");
                Data.LastFinish=null;
                Current=new Session {Subject=subject.Trim()};
                Data.Sessions.Add(Current);
            }
            active=new SpanEntry {StartUtc=now,EndUtc=now};
            Current.Spans.Add(active);
        }
        Running=true;
    }
    public void Pause(){
        Running=false;
        if(active!=null && active.StartUtc==active.EndUtc) Current.Spans.Remove(active);
        active=null;
    }
    public void SkipBreak(){
        if(!Resting)return;
        Pause(); Data.RestSeconds=0;
    }
    public void Advance(double seconds){
        if(!Running || seconds<=0)return;
        if(seconds>5){Pause();Signal="Paused after inactivity";return;}
        if(Resting){
            Data.RestSeconds=Math.Max(0,Data.RestSeconds-seconds);
            if(Data.RestSeconds<=0.000001){
                Data.RestSeconds=0;Pause();Signal="Break complete. Start when ready.";
            }
            return;
        }
        double use=Data.Pomodoro ? Math.Min(seconds,Left) : seconds;
        active.EndUtc=active.EndUtc.AddTicks((long)Math.Round(use*TimeSpan.TicksPerSecond));
        if(Data.Pomodoro && Left<0.000001){
            active=null; Data.Rounds++; Current.CompletedRounds++; Data.FocusBase=Studied;
            Data.RestSeconds=RestLength*60-Math.Max(0,seconds-use); Signal="Focus complete. "+Phase+" started.";
        }
    }
    public Session LastSession {
        get {
            var saved=Data.LastFinish;
            if(Current!=null || Running || saved==null || saved.Stopwatch==Data.Pomodoro)return null;
            var session=Data.Sessions.FirstOrDefault(s=>s.Id==saved.SessionId && s.Finished && s.Spans.Count>0);
            if(session==null || saved.Stopwatch)return session;
            if(saved.FocusMinutes!=Data.FocusMinutes || saved.ShortMinutes!=Data.ShortMinutes ||
               saved.LongMinutes!=Data.LongMinutes || saved.Rounds<0 ||
               !(saved.FocusElapsed>=0 && saved.FocusElapsed<Data.FocusMinutes*60) ||
               !(saved.RestSeconds>=0 && saved.RestSeconds<=(saved.Rounds%4==0?Data.LongMinutes:Data.ShortMinutes)*60))return null;
            return session.CompletedRounds>=saved.Rounds && session.Seconds+0.01>=saved.FocusElapsed ? session : null;
        }
    }
    public bool CanUndoFinish {get{return LastSession!=null;}}
    public bool UndoFinish(){
        var session=LastSession;
        if(session==null)return false;
        var saved=Data.LastFinish;
        Current=session;
        Current.Finished=false;
        Data.Rounds=Data.Pomodoro?session.CompletedRounds:0;
        Data.FocusBase=Data.Pomodoro?Math.Max(0,Studied-saved.FocusElapsed):0;
        Data.RestSeconds=Data.Pomodoro?saved.RestSeconds:0;
        Data.LastFinish=null;
        Signal=null;
        return true;
    }
    public bool ContinueSession(DateTime now){
        if(!UndoFinish())return false;
        Start(Current.Subject,now);
        return true;
    }
    public void Finish(){
        Pause();
        if(Current!=null){
            Data.LastFinish=Current.Spans.Count>0 ? new FinishedCycle {
                Stopwatch=!Data.Pomodoro,
                SessionId=Current.Id,Rounds=Data.Rounds,FocusElapsed=Math.Max(0,Studied-Data.FocusBase),
                RestSeconds=Data.RestSeconds,FocusMinutes=Data.FocusMinutes,
                ShortMinutes=Data.ShortMinutes,LongMinutes=Data.LongMinutes
            } : null;
            Current.Finished=true;
            if(Current.Spans.Count==0)Data.Sessions.Remove(Current);
            Current=null;
        }
        ResetCycle();
    }
}
}
