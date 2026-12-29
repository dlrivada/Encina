```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,306.3 ns |  66,063.8 ns | 3,621.18 ns | 3,586.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   240.3 ns |     326.5 ns |    17.90 ns |   230.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,972.7 ns |  63,799.7 ns | 3,497.08 ns | 3,106.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   254.0 ns |     686.7 ns |    37.64 ns |   270.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   293.7 ns |     895.7 ns |    49.10 ns |   271.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   287.3 ns |     532.0 ns |    29.16 ns |   271.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   280.3 ns |     365.0 ns |    20.01 ns |   281.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 6,916.3 ns | 116,613.3 ns | 6,391.97 ns | 3,266.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 5,089.3 ns |  67,115.2 ns | 3,678.81 ns | 3,226.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,425.3 ns |  67,412.8 ns | 3,695.12 ns | 2,475.0 ns |      96 B |
