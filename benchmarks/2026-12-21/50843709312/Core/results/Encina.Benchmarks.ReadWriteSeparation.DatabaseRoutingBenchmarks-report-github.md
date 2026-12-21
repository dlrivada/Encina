```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,313.0 ns | 69,346.7 ns | 3,801.13 ns | 3,286.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   237.0 ns |    590.3 ns |    32.36 ns |   251.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 5,206.3 ns | 61,154.8 ns | 3,352.10 ns | 3,276.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   274.0 ns |    286.7 ns |    15.72 ns |   271.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   314.3 ns |    759.5 ns |    41.63 ns |   301.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   274.3 ns |    379.8 ns |    20.82 ns |   281.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   296.7 ns |    379.8 ns |    20.82 ns |   290.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,899.3 ns | 70,178.0 ns | 3,846.69 ns | 2,846.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,898.7 ns | 68,140.7 ns | 3,735.02 ns | 2,915.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,485.0 ns | 67,845.3 ns | 3,718.83 ns | 2,735.0 ns |      96 B |
