```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.71GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,804.7 ns | 77,981.1 ns | 4,274.40 ns | 2,386.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   204.7 ns |  2,295.6 ns |   125.83 ns |   188.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 6,982.7 ns | 88,193.1 ns | 4,834.16 ns | 9,273.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   346.7 ns |  3,183.3 ns |   174.49 ns |   399.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   340.3 ns |  2,206.7 ns |   120.96 ns |   271.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   180.0 ns |    998.8 ns |    54.74 ns |   207.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   196.7 ns |  2,181.2 ns |   119.56 ns |   161.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 7,008.7 ns | 58,906.6 ns | 3,228.87 ns | 7,600.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 3,640.3 ns | 81,272.0 ns | 4,454.79 ns | 1,549.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,318.7 ns | 60,102.9 ns | 3,294.45 ns | 3,012.0 ns |      96 B |
