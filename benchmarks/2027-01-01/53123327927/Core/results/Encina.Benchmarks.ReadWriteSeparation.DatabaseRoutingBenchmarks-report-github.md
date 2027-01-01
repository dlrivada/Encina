```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.36 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,323.3 ns | 65,721.7 ns | 3,602.43 ns | 2,263.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   154.0 ns |    426.7 ns |    23.39 ns |   141.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,852.3 ns | 59,328.4 ns | 3,251.99 ns | 2,373.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   183.7 ns |  1,562.0 ns |    85.62 ns |   150.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   173.3 ns |    278.7 ns |    15.28 ns |   170.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   157.0 ns |    593.1 ns |    32.51 ns |   170.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   180.0 ns |    657.8 ns |    36.06 ns |   170.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 3,896.0 ns | 66,210.9 ns | 3,629.24 ns | 2,284.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 3,915.7 ns | 65,062.7 ns | 3,566.31 ns | 2,233.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,508.7 ns | 63,955.6 ns | 3,505.62 ns | 1,883.0 ns |      96 B |
