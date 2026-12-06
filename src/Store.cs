using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace Zhaoxi
{
    [DataContract]
    public class Note
    {
        [DataMember] public string Id = Guid.NewGuid().ToString("N");
        [DataMember] public string Text;
        [DataMember] public string Period = "";
        [DataMember] public bool Done;
        [DataMember] public bool Idea;
        [DataMember] public string Created;
        [DataMember] public string Archived;
    }

    [DataContract]
    public class Occasion
    {
        [DataMember] public string Title;
        [DataMember] public string Day;
        [DataMember] public bool Annual;
        [DataMember(EmitDefaultValue=false)] public bool Lunar;
        [DataMember(EmitDefaultValue=false)] public string LastReminderDay;
        [DataMember(EmitDefaultValue=false)] public string Artwork;
    }

    [DataContract]
    public class Journal
    {
        [DataMember] public List<Note> Notes = new List<Note>();
        [DataMember] public bool Numbers;
        [DataMember(EmitDefaultValue=false)] public bool NoMarker;
        [DataMember(EmitDefaultValue=false)] public int Theme;
        [DataMember(EmitDefaultValue=false)] public string MonitorFirst,MonitorSecond,WeatherCity;
        [DataMember(EmitDefaultValue=false)] public bool HideWeather,HideMonitor;
        [DataMember(EmitDefaultValue=false)] public int MonitorInterval;
        [DataMember(EmitDefaultValue=false)] public int Transparency;
        [DataMember(EmitDefaultValue=false)] public int WindowWidth;
        [DataMember(EmitDefaultValue=false)] public int WindowHeight;
        [DataMember] public string Draft = "";
        [DataMember] public string IdeaDraft = "";
        [DataMember] public List<Occasion> Occasions = new List<Occasion>();
        [DataMember] public bool Locked;
        [DataMember] public bool Minimal;
        [DataMember] public bool Positioned;
        [DataMember] public int X;
        [DataMember] public int Y;
    }

    internal static class Store
    {
        private static readonly string FileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
            File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"朝夕数据.json")) ? "朝夕数据.json" :
            File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"潮汐录数据.json")) ? "潮汐录数据.json" : "潮汐笺数据.json");
        private static readonly DataContractJsonSerializer Serializer = new DataContractJsonSerializer(typeof(Journal));

        public static Journal Load()
        {
            if (!File.Exists(FileName)) return new Journal();
            using (FileStream file = File.OpenRead(FileName))
            {
                Journal journal = (Journal)Serializer.ReadObject(file);
                if (journal == null || journal.Notes == null || journal.Notes.Exists(n => n == null || string.IsNullOrWhiteSpace(n.Text)))
                    throw new InvalidDataException("记录文件不完整。");
                if (journal.Occasions==null) journal.Occasions=new List<Occasion>();
                return journal;
            }
        }

        public static void Save(Journal journal)
        {
            string temp = FileName + ".tmp";
            using (FileStream file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                Serializer.WriteObject(file, journal);
                file.Flush(true);
            }
            if (File.Exists(FileName)) File.Replace(temp, FileName, FileName + ".bak");
            else File.Move(temp, FileName);
        }
    }
}
