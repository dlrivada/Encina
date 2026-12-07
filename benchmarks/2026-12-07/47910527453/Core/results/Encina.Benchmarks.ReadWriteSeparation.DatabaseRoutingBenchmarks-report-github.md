```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.84GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean        | Error        | StdDev       | Median     | Allocated |
|--------------------------------------- |------------:|-------------:|-------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    |  6,276.0 ns |  89,689.8 ns |  4,916.20 ns | 4,076.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |    307.3 ns |   1,705.6 ns |     93.49 ns |   351.0 ns |         - |
| DatabaseRoutingScope.ForRead()         |  5,575.0 ns |  83,229.8 ns |  4,562.11 ns | 3,756.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |    230.3 ns |   1,204.7 ns |     66.03 ns |   240.0 ns |         - |
| &#39;Read HasIntent&#39;                       |    243.3 ns |     278.7 ns |     15.28 ns |   240.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |    287.0 ns |   1,961.3 ns |    107.50 ns |   230.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |    327.0 ns |   1,516.2 ns |     83.11 ns |   301.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        |  5,314.3 ns |  78,294.6 ns |  4,291.59 ns | 3,435.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   |  4,974.0 ns |  80,962.3 ns |  4,437.82 ns | 2,934.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 11,316.7 ns | 190,775.2 ns | 10,457.03 ns | 9,684.0 ns |      96 B |
