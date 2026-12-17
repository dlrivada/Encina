```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,121.7 ns | 67,568.1 ns | 3,703.64 ns | 2,461.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   137.0 ns |    776.6 ns |    42.57 ns |   129.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,845.0 ns | 67,856.3 ns | 3,719.43 ns | 2,092.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   160.7 ns |    656.9 ns |    36.00 ns |   160.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   178.7 ns |    717.2 ns |    39.31 ns |   158.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   205.3 ns |    990.1 ns |    54.27 ns |   174.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   203.3 ns |    738.9 ns |    40.50 ns |   221.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,028.0 ns | 77,481.8 ns | 4,247.04 ns | 1,700.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 3,917.0 ns | 71,520.8 ns | 3,920.29 ns | 1,966.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,945.7 ns | 58,480.4 ns | 3,205.51 ns | 3,204.0 ns |      96 B |
