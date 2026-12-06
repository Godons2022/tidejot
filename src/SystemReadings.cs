using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Zhaoxi
{
    internal sealed class SystemReadings : IDisposable
    {
        private IntPtr query;
        private IntPtr arrayBuffer;
        private uint capacity;
        private readonly Dictionary<string,double> engines=new Dictionary<string,double>();
        private readonly Dictionary<string,IntPtr> counters=new Dictionary<string,IntPtr>();
        private const uint DoubleValue=0x200, MoreData=0x800007D2;
        [StructLayout(LayoutKind.Sequential)] private struct Value { public uint Status; public double Number; }
        [StructLayout(LayoutKind.Sequential)] private struct Item { public IntPtr Name; public Value Value; }
        [StructLayout(LayoutKind.Sequential)] private class Memory
        {
            public uint Length=64,Load;
            public ulong Physical,FreePhysical,Page,FreePage,Virtual,FreeVirtual,Extended;
        }
        [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx([In,Out] Memory info);
        [DllImport("pdh.dll",CharSet=CharSet.Unicode)] private static extern uint PdhOpenQuery(string source,UIntPtr user,out IntPtr query);
        [DllImport("pdh.dll",CharSet=CharSet.Unicode)] private static extern uint PdhAddEnglishCounter(IntPtr query,string path,UIntPtr user,out IntPtr counter);
        [DllImport("pdh.dll")] private static extern uint PdhCollectQueryData(IntPtr query);
        [DllImport("pdh.dll")] private static extern uint PdhCloseQuery(IntPtr query);
        [DllImport("pdh.dll")] private static extern uint PdhGetFormattedCounterValue(IntPtr counter,uint format,IntPtr type,out Value value);
        [DllImport("pdh.dll",CharSet=CharSet.Unicode)] private static extern uint PdhGetFormattedCounterArray(IntPtr counter,uint format,ref uint bytes,out uint count,IntPtr buffer);

        internal SystemReadings(string first,string second)
        {
            if(PdhOpenQuery(null,UIntPtr.Zero,out query)!=0)return;
            foreach(string key in new[]{first,second})
            {
                switch(key)
                {
                    case "CPU": Add(key,@"\Processor(_Total)\% Processor Time");break;
                    case "显卡": Add(key,@"\GPU Engine(*)\Utilization Percentage");break;
                    case "磁盘": Add(key,@"\PhysicalDisk(_Total)\% Idle Time");break;
                    case "上传": case "下载": case "网速":
                        if(key!="下载")Add("上传",@"\Network Interface(*)\Bytes Sent/sec");
                        if(key!="上传")Add("下载",@"\Network Interface(*)\Bytes Received/sec");
                        break;
                }
            }
        }
        private void Add(string key,string path)
        {
            IntPtr handle;
            if(!counters.ContainsKey(key) && PdhAddEnglishCounter(query,path,UIntPtr.Zero,out handle)==0)counters.Add(key,handle);
        }
        internal void Collect(){if(query!=IntPtr.Zero)PdhCollectQueryData(query);}
        private double ArrayValue(string key)
        {
            IntPtr counter;
            if(!counters.TryGetValue(key,out counter))return double.NaN;
            uint bytes=capacity,count;
            uint status=PdhGetFormattedCounterArray(counter,DoubleValue,ref bytes,out count,arrayBuffer);
            if(status==MoreData)
            {
                if(arrayBuffer!=IntPtr.Zero)
                {
                    bytes=0;
                    if(PdhGetFormattedCounterArray(counter,DoubleValue,ref bytes,out count,IntPtr.Zero)!=MoreData)return double.NaN;
                }
                if(bytes==0)return double.NaN;
                var next=Marshal.AllocHGlobal(checked((int)bytes));
                Marshal.FreeHGlobal(arrayBuffer);arrayBuffer=next;capacity=bytes;
                status=PdhGetFormattedCounterArray(counter,DoubleValue,ref bytes,out count,arrayBuffer);
            }
            if(status!=0)return double.NaN;
            int stride=Marshal.SizeOf(typeof(Item));
            double total=0,max=0;bool valid=false;
            engines.Clear();
            for(int i=0;i<count;i++)
            {
                var item=Marshal.PtrToStructure<Item>(IntPtr.Add(arrayBuffer,i*stride));
                if(item.Value.Status>1)continue;
                valid=true;
                if(item.Value.Number==0)continue;
                if(key!="显卡"){total+=item.Value.Number;continue;}
                string name=Marshal.PtrToStringUni(item.Name);
                int luid=name.IndexOf("luid_",StringComparison.OrdinalIgnoreCase);
                string engine=luid>=0 ? name.Substring(luid) : name;
                double previous;engines.TryGetValue(engine,out previous);
                engines[engine]=previous+item.Value.Number;max=Math.Max(max,engines[engine]);
            }
            return valid ? (key=="显卡" ? max : total) : double.NaN;
        }
        internal double Read(string key)
        {
            double value;
            if(key=="上传" || key=="下载" || key=="网速")
            {
                value=key=="网速" ? ArrayValue("上传")+ArrayValue("下载") : ArrayValue(key);
                return value;
            }
            if(key=="显卡")value=ArrayValue(key);
            else if(key=="内存"){var info=new Memory();value=GlobalMemoryStatusEx(info) ? info.Load : double.NaN;}
            else
            {
                IntPtr handle;Value sample;
                if(!counters.TryGetValue(key,out handle) || PdhGetFormattedCounterValue(handle,DoubleValue,IntPtr.Zero,out sample)!=0 || sample.Status>1)return double.NaN;
                value=key=="磁盘" ? 100-sample.Number : sample.Number;
            }
            return Math.Max(0,Math.Min(100,value));
        }
        public void Dispose()
        {
            if(query!=IntPtr.Zero){PdhCloseQuery(query);query=IntPtr.Zero;}
            Marshal.FreeHGlobal(arrayBuffer);arrayBuffer=IntPtr.Zero;capacity=0;
        }
    }
}
