```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,390.3 ns |  71,133.0 ns | 3,899.04 ns | 3,296.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   307.0 ns |     426.7 ns |    23.39 ns |   320.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,828.7 ns |  70,315.9 ns | 3,854.25 ns | 2,725.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   390.7 ns |     903.1 ns |    49.50 ns |   391.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   291.0 ns |     965.4 ns |    52.92 ns |   271.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   307.0 ns |     377.0 ns |    20.66 ns |   301.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   303.7 ns |     832.1 ns |    45.61 ns |   300.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,802.3 ns |  70,094.4 ns | 3,842.11 ns | 2,695.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 5,176.7 ns |  67,512.6 ns | 3,700.59 ns | 3,577.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 5,543.7 ns | 118,267.1 ns | 6,482.62 ns | 2,044.0 ns |      96 B |
