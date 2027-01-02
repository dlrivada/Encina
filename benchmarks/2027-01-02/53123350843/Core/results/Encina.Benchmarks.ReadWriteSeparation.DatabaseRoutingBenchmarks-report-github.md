```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,423.7 ns | 76,922.0 ns | 4,216.35 ns | 3,146.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   240.0 ns |    364.9 ns |    20.00 ns |   240.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,895.7 ns | 66,372.7 ns | 3,638.11 ns | 3,156.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   260.7 ns |    182.7 ns |    10.02 ns |   260.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   290.3 ns |    182.7 ns |    10.02 ns |   291.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   264.0 ns |    426.7 ns |    23.39 ns |   251.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   274.0 ns |    426.7 ns |    23.39 ns |   261.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,799.3 ns | 64,055.7 ns | 3,511.11 ns | 2,976.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 5,173.3 ns | 69,313.2 ns | 3,799.29 ns | 3,106.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,508.7 ns | 68,440.7 ns | 3,751.47 ns | 2,495.0 ns |      96 B |
