```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 3,321.7 ns |  56,596.9 ns | 3,102.27 ns | 1,973.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   113.7 ns |     694.8 ns |    38.08 ns |   131.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,151.3 ns |  67,735.8 ns | 3,712.83 ns | 1,352.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   120.0 ns |     547.3 ns |    30.00 ns |   120.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   123.3 ns |   1,187.0 ns |    65.06 ns |   120.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   140.3 ns |     650.2 ns |    35.64 ns |   130.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   136.7 ns |   1,004.8 ns |    55.08 ns |   140.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,674.0 ns |  55,923.3 ns | 3,065.35 ns | 1,062.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 2,527.3 ns |  53,080.9 ns | 2,909.55 ns | 1,052.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,180.0 ns | 106,133.7 ns | 5,817.55 ns | 1,152.0 ns |      96 B |
