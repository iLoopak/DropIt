using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using DropIt;

internal static partial class StrataAudit
{
    // Bitwise binary transcript of every real accepted solver contact and
    // paid receipt across the complete outside audit, not a sampled visual.
    static bool TraceEnabled;
    static readonly byte[] traceBuffer=new byte[65536];
    static int traceSize;
    static long traceFloors,traceRuns;
    static readonly IncrementalHash traceHash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    static void AddTrace(long v)
    {
        if(traceSize==traceBuffer.Length){traceHash.AppendData(traceBuffer);traceSize=0;}
        BinaryPrimitives.WriteInt64LittleEndian(traceBuffer.AsSpan(traceSize,8),v);traceSize+=8;
    }
    static void D(double v)=>AddTrace(BitConverter.DoubleToInt64Bits(v));
    static void TraceFall(Fall f,EconomyReceipt r,double seconds,bool won)
    {
        traceRuns++;traceFloors+=f.Count;
        AddTrace(f.Stack.Seed);AddTrace(f.LaunchRank);D(f.AimX);D(f.X);D(f.Bottom);D(f.Time);D(seconds);
        AddTrace(f.Count);AddTrace(f.OpenedCount);AddTrace(f.StopFloor);AddTrace(f.ExcursionGap);AddTrace(f.NewStrata);AddTrace(won?1:0);
        AddTrace(f.OutsideFlight?.Direction??0);D(f.OutsideFlight?.Start??-1);D(f.OutsideFlight?.Duration??0);
        AddTrace(f.OutsideFlight?.TrimDirection??0);D(f.OutsideFlight?.TrimAt??-1);
        for(int i=0;i<f.Count;i++)
        {
            var h=f.Events[i];AddTrace(h.Storey);AddTrace(h.Floor);D(h.X);D(h.Time);D(h.Speed);D(h.Energy);
            D(h.NominalResistance);D(h.Resistance);AddTrace(h.StrataBit);
            AddTrace((h.Open?1:0)|(h.Bypassed?2:0)|(h.Boosted?4:0)|(h.IsCoreTarget?8:0));
        }
        AddTrace(r.Attempt);AddTrace(r.Slabs);AddTrace(r.Fixtures);AddTrace(r.Warmup);AddTrace(r.Risk);AddTrace(r.Catch);AddTrace(r.Credited);
    }
    static void FinishTrace()
    {
        if(traceSize>0)traceHash.AppendData(traceBuffer,0,traceSize);
        Console.WriteLine($"CONTACT TRACE: {traceRuns} attempted physical drops, {traceFloors} real contact records. SHA-256 {Convert.ToHexString(traceHash.GetHashAndReset()).ToLowerInvariant()}");
    }
}
