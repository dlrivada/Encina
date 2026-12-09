```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.82GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,202.7 ns | 74,537.8 ns | 4,085.67 ns | 2,975.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   244.0 ns |    410.8 ns |    22.52 ns |   231.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,902.7 ns | 75,861.7 ns | 4,158.24 ns | 2,716.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   274.0 ns |    641.7 ns |    35.17 ns |   270.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   267.3 ns |    216.1 ns |    11.85 ns |   261.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   274.3 ns |    278.7 ns |    15.28 ns |   271.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   267.3 ns |    216.1 ns |    11.85 ns |   261.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,869.0 ns | 67,436.3 ns | 3,696.41 ns | 2,996.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 5,102.7 ns | 70,997.5 ns | 3,891.61 ns | 3,216.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,161.0 ns | 72,019.2 ns | 3,947.62 ns | 2,034.0 ns |      96 B |
