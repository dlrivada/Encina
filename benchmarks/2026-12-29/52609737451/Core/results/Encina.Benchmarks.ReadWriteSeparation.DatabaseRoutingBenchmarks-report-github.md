```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.78GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.41 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean        | Error        | StdDev       | Median     | Allocated |
|--------------------------------------- |------------:|-------------:|-------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 11,069.7 ns | 262,438.8 ns | 14,385.16 ns | 3,192.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |    198.0 ns |     869.4 ns |     47.66 ns |   224.0 ns |         - |
| DatabaseRoutingScope.ForRead()         |  4,806.0 ns |  77,004.4 ns |  4,220.87 ns | 2,842.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |    186.0 ns |   1,306.8 ns |     71.63 ns |   191.0 ns |         - |
| &#39;Read HasIntent&#39;                       |    266.7 ns |     958.2 ns |     52.52 ns |   265.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |    182.7 ns |     844.8 ns |     46.31 ns |   201.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |    205.0 ns |     587.2 ns |     32.19 ns |   201.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        |  4,342.7 ns |  70,670.5 ns |  3,873.69 ns | 2,415.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   |  6,331.7 ns | 119,753.0 ns |  6,564.06 ns | 3,210.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         |  4,117.7 ns |  69,503.4 ns |  3,809.71 ns | 2,435.0 ns |      96 B |
