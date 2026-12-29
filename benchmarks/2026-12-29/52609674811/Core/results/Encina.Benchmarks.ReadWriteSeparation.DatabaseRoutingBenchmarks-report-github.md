```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean        | Error        | StdDev      | Median      | Allocated |
|--------------------------------------- |------------:|-------------:|------------:|------------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 11,581.7 ns | 144,333.1 ns | 7,911.38 ns | 13,846.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |    241.0 ns |     182.4 ns |    10.00 ns |    241.0 ns |         - |
| DatabaseRoutingScope.ForRead()         |  4,742.0 ns |  67,394.8 ns | 3,694.13 ns |  2,875.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |    263.7 ns |     216.1 ns |    11.85 ns |    270.0 ns |         - |
| &#39;Read HasIntent&#39;                       |    303.3 ns |     640.7 ns |    35.12 ns |    300.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |    294.3 ns |     278.7 ns |    15.28 ns |    291.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |    307.3 ns |     288.7 ns |    15.82 ns |    311.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        |  5,029.0 ns |  68,030.3 ns | 3,728.97 ns |  3,105.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   |  4,752.3 ns |  72,477.4 ns | 3,972.73 ns |  2,595.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         |  4,501.7 ns |  71,415.2 ns | 3,914.51 ns |  2,565.0 ns |      96 B |
