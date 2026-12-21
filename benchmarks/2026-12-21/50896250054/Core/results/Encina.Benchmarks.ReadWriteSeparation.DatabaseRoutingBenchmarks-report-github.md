```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.78 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,303.0 ns | 62,144.7 ns | 3,406.36 ns | 2,634.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   156.7 ns |    640.7 ns |    35.12 ns |   160.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,989.3 ns | 68,517.8 ns | 3,755.69 ns | 1,963.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   150.0 ns |    316.0 ns |    17.32 ns |   140.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   133.7 ns |    919.5 ns |    50.40 ns |   141.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   183.3 ns |    379.8 ns |    20.82 ns |   190.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   186.7 ns |    586.5 ns |    32.15 ns |   200.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 3,896.0 ns | 68,238.5 ns | 3,740.38 ns | 1,852.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,717.3 ns | 62,121.0 ns | 3,405.06 ns | 2,945.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,116.3 ns | 74,374.5 ns | 4,076.72 ns | 2,043.0 ns |      96 B |
