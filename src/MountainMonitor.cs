using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Globalization;
using System.Threading.Tasks;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private static readonly string[] Metrics={"CPU","显卡","内存","磁盘","上传","下载","网速"};
        private readonly DispatcherTimer monitorTimer=new DispatcherTimer {Interval=TimeSpan.FromSeconds(3)};
        private SystemReadings sampler;
        private bool sampling,fetching,monitorClosed;
        private string sampledFirst,sampledSecond,weatherLocation;
        private DateTime nextWeather;
        private string weatherText="—",weatherDetail;
        private string FirstMetric {get{return Metrics.Contains(book.MonitorFirst) ? book.MonitorFirst : "CPU";}}
        private string SecondMetric {get{return Metrics.Contains(book.MonitorSecond) ? book.MonitorSecond : "显卡";}}

        private void WireMonitor()
        {
            Btn("MonitorButton").Click+=(s,e)=>MonitorSettings(Btn("MonitorButton"));
            monitorTimer.Tick+=(s,e)=>RefreshMonitor();
            Window.Closed+=(s,e)=>{
                monitorClosed=true;monitorTimer.Stop();
                if(!sampling && sampler!=null)sampler.Dispose();
            };
            Get<Grid>("TodayHeader").IsVisibleChanged+=(s,e)=>UpdateMonitorLayout();
            Window.StateChanged+=(s,e)=>UpdateMonitorLayout();
            UpdateMonitorLayout();
        }
        private void ReleaseIdleSampler()
        {
            if(!sampling && !monitorTimer.IsEnabled && sampler!=null){sampler.Dispose();sampler=null;}
        }
        private void UpdateMonitorLayout()
        {
            monitorTimer.Interval=TimeSpan.FromSeconds(SampleSeconds);
            Btn("MonitorButton").Visibility=book.HideMonitor ? Visibility.Collapsed : Visibility.Visible;
            Get<Image>("Hills").Margin=new Thickness(0,0,book.HideMonitor ? 0 : book.HideWeather ? 60 : 114,0);
            Get<Border>("WeatherBlock").Visibility=book.HideWeather ? Visibility.Collapsed : Visibility.Visible;
            if(monitorClosed || book.HideMonitor || sessionLocked || Window.WindowState==WindowState.Minimized || !Get<Grid>("TodayHeader").IsVisible)
            {
                monitorTimer.Stop();return;
            }
            PaintReadings();monitorTimer.Start();RefreshMonitor();
        }
        private void RefreshMonitor()
        {
            if(monitorClosed || book.HideMonitor || !Get<Grid>("TodayHeader").IsVisible)return;
            string city=(book.WeatherCity ?? "").Trim();
            if(weatherLocation!=city)
            {
                weatherLocation=city;weatherText="—";weatherDetail=null;weatherFailed=false;nextWeather=DateTime.MinValue;
                PaintWeather();
            }
            if(!book.HideWeather && !fetching && DateTime.UtcNow>=nextWeather)RefreshWeather(city);
            if(sampling)return;
            string first=FirstMetric,second=SecondMetric;
            sampling=true;
            Task.Run(()=>{
                if(sampler==null || first!=sampledFirst || second!=sampledSecond)
                {
                    if(sampler!=null)sampler.Dispose();
                    sampler=new SystemReadings(first,second);sampledFirst=first;sampledSecond=second;
                }
                sampler.Collect();return new[]{sampler.Read(first),sampler.Read(second)};
            }).ContinueWith(task=>{
                var values=task.IsFaulted ? new[]{double.NaN,double.NaN} : task.Result;
                if(task.IsFaulted)System.Diagnostics.Debug.WriteLine(task.Exception);
                Window.Dispatcher.BeginInvoke(new Action(()=>{
                    sampling=false;
                    if(monitorClosed){if(sampler!=null)sampler.Dispose();return;}
                    if(!monitorTimer.IsEnabled){ReleaseIdleSampler();return;}
                    if(first!=FirstMetric || second!=SecondMetric)return;
                    RecordReading(first,values[0]);
                    RecordReading(second,values[1]);PaintReadings();
                }));
            });
        }
        [DataContract] private sealed class WeatherReply
        {
            [DataMember] public WeatherCondition[] current_condition {get;set;}
            [DataMember] public WeatherArea[] nearest_area {get;set;}
        }
        [DataContract] private sealed class WeatherCondition
        {
            [DataMember] public string temp_C {get;set;}
            [DataMember] public string weatherCode {get;set;}
            [DataMember] public string observation_time {get;set;}
        }
        [DataContract] private sealed class WeatherArea {[DataMember] public WeatherWord[] areaName {get;set;}}
        [DataContract] private sealed class WeatherWord {[DataMember] public string value {get;set;}}
        private static string[] FetchWeather(string city)
        {
            ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
            var request=(HttpWebRequest)WebRequest.Create("https://wttr.in/"+Uri.EscapeDataString(city)+"?format=j1");
            request.Timeout=12000;request.ReadWriteTimeout=12000;request.UserAgent="TideJot";request.Accept="application/json";
            using(var response=request.GetResponse())
            using(var stream=response.GetResponseStream())
            {
                var data=(WeatherReply)new DataContractJsonSerializer(typeof(WeatherReply)).ReadObject(stream);
                var current=data.current_condition.First();
                double temperature=double.Parse(current.temp_C,CultureInfo.InvariantCulture);
                string icon;
                switch(current.weatherCode)
                {
                    case "113":icon="☀";break;
                    case "116":icon="⛅";break;
                    case "119":case "122":icon="☁";break;
                    case "143":case "248":case "260":icon="≋";break;
                    case "179":case "182":case "185":case "227":case "230":case "317":case "320":case "323":case "326":case "329":case "332":case "335":case "338":case "350":case "362":case "365":case "368":case "371":case "374":case "377":case "392":case "395":icon="❄";break;
                    case "200":case "386":case "389":icon="ϟ";break;
                    default:icon="☂";break;
                }
                string area=data.nearest_area.First().areaName.First().value;
                var condition=icon=="☀" ? "晴" : icon=="⛅" ? "多云" : icon=="☁" ? "阴" : icon=="≋" ? "雾" :
                    icon=="❄" ? "雨雪" : icon=="ϟ" ? "雷雨" : "有雨";
                DateTime observed;
                string time=DateTime.TryParseExact(current.observation_time,"hh:mm tt",CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out observed) ? observed.ToLocalTime().ToString("HH:mm")+" 观测" : "天气观测";
                return new[]{icon+" "+temperature.ToString("0.#")+"°",area+" · "+condition+"\n"+time+" · wttr.in"};
            }
        }
        private void RefreshWeather(string city)
        {
            fetching=true;
            Task.Run(()=>FetchWeather(city)).ContinueWith(task=>{
                var result=task.IsFaulted ? null : task.Result;
                if(task.IsFaulted)System.Diagnostics.Debug.WriteLine(task.Exception);
                Window.Dispatcher.BeginInvoke(new Action(()=>{
                    fetching=false;
                    if(monitorClosed || city!=(book.WeatherCity ?? ""))return;
                    weatherFailed=result==null;if(result!=null){weatherText=result[0];weatherDetail=result[1];}
                    nextWeather=DateTime.UtcNow.AddMinutes(result==null ? 3 : 20);
                    PaintWeather();
                    Get<Border>("WeatherBlock").ToolTip=result!=null ? weatherDetail :
                        weatherDetail==null ? "天气暂不可用，稍后重试" : "上次天气 · "+weatherDetail;
                }));
            });
        }
    }
}
