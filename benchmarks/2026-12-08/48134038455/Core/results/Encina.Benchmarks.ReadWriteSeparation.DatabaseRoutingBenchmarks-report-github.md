```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,503.7 ns |  68,551.0 ns | 3,757.51 ns | 3,507.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   303.7 ns |     650.2 ns |    35.64 ns |   300.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,959.3 ns |  69,089.3 ns | 3,787.02 ns | 3,096.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   307.3 ns |     680.3 ns |    37.29 ns |   291.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   290.7 ns |     789.0 ns |    43.25 ns |   311.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   277.0 ns |     906.1 ns |    49.67 ns |   300.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   340.7 ns |     493.0 ns |    27.02 ns |   351.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 6,261.7 ns | 119,677.8 ns | 6,559.94 ns | 2,545.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,912.7 ns |  66,972.2 ns | 3,670.97 ns | 2,945.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,378.3 ns |  67,281.7 ns | 3,687.94 ns | 2,504.0 ns |      96 B |
