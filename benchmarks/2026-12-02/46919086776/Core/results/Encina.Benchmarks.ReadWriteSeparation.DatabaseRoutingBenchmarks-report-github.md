```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,503.3 ns |  61,891.4 ns | 3,392.47 ns | 2,774.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   214.3 ns |     822.7 ns |    45.09 ns |   211.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,956.3 ns |  69,760.8 ns | 3,823.82 ns | 1,993.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   230.3 ns |     921.3 ns |    50.50 ns |   230.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   174.0 ns |     749.3 ns |    41.07 ns |   161.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   190.0 ns |   1,015.8 ns |    55.68 ns |   200.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   183.3 ns |     822.7 ns |    45.09 ns |   180.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 6,022.3 ns | 118,489.4 ns | 6,494.80 ns | 2,644.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,096.3 ns |  68,792.5 ns | 3,770.75 ns | 2,143.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,049.7 ns |  67,597.7 ns | 3,705.26 ns | 2,324.0 ns |      96 B |
