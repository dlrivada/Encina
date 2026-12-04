```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,089.7 ns | 63,574.8 ns | 3,484.75 ns | 2,174.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   197.3 ns |    468.8 ns |    25.70 ns |   201.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,039.3 ns | 64,434.9 ns | 3,531.89 ns | 2,664.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   203.7 ns |    450.7 ns |    24.70 ns |   200.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   183.7 ns |    632.1 ns |    34.65 ns |   180.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   194.0 ns |    735.9 ns |    40.34 ns |   200.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   206.7 ns |    737.3 ns |    40.41 ns |   200.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 3,993.0 ns | 55,862.2 ns | 3,061.99 ns | 2,614.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 3,908.7 ns | 60,925.2 ns | 3,339.51 ns | 2,363.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,205.0 ns | 56,313.7 ns | 3,086.74 ns | 1,753.0 ns |      96 B |
