```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.71GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.44 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                                 | Mean       | Error     | StdDev    | Allocated |
|--------------------------------------- |-----------:|----------:|----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 2,842.1 ns | 143.17 ns | 205.32 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   264.0 ns |  22.75 ns |  31.89 ns |         - |
| DatabaseRoutingScope.ForRead()         | 2,619.9 ns | 133.47 ns | 187.11 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   275.6 ns |  18.93 ns |  27.15 ns |         - |
| &#39;Read HasIntent&#39;                       |   271.1 ns |  18.22 ns |  27.26 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   292.3 ns |  14.71 ns |  21.57 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   266.8 ns |  33.46 ns |  46.91 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,547.9 ns | 168.57 ns | 236.31 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 2,418.6 ns | 145.00 ns | 203.27 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 1,957.7 ns | 109.30 ns | 145.92 ns |      96 B |
