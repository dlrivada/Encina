```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,157.7 ns |  76,266.1 ns | 4,180.40 ns | 3,015.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   260.3 ns |   2,996.7 ns |   164.26 ns |   220.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,176.0 ns |  66,624.9 ns | 3,651.93 ns | 2,143.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   213.7 ns |     747.8 ns |    40.99 ns |   190.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   230.7 ns |     784.8 ns |    43.02 ns |   211.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   250.0 ns |   1,672.1 ns |    91.65 ns |   230.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   213.7 ns |   1,048.1 ns |    57.45 ns |   181.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 5,128.0 ns | 102,259.6 ns | 5,605.19 ns | 2,043.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,276.3 ns |  63,240.9 ns | 3,466.45 ns | 2,764.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,458.7 ns |  60,648.7 ns | 3,324.36 ns | 1,733.0 ns |      96 B |
