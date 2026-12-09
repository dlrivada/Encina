```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,590.3 ns | 71,235.0 ns | 3,904.63 ns | 3,346.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   293.7 ns |    996.0 ns |    54.59 ns |   290.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,876.0 ns | 66,321.9 ns | 3,635.33 ns | 2,986.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   293.3 ns |    105.3 ns |     5.77 ns |   290.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   287.0 ns |    460.5 ns |    25.24 ns |   291.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   270.7 ns |    493.0 ns |    27.02 ns |   281.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   250.3 ns |    365.0 ns |    20.01 ns |   251.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 5,075.7 ns | 79,211.7 ns | 4,341.86 ns | 2,665.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 5,052.7 ns | 65,107.4 ns | 3,568.75 ns | 3,196.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,471.7 ns | 66,360.6 ns | 3,637.45 ns | 2,695.0 ns |      96 B |
