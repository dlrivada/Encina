```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,745.7 ns | 56,990.6 ns | 3,123.85 ns | 3,320.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   274.0 ns |  1,580.1 ns |    86.61 ns |   279.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,761.0 ns | 83,008.1 ns | 4,549.96 ns | 1,495.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   160.3 ns |  1,122.6 ns |    61.53 ns |   158.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   249.7 ns |  1,331.8 ns |    73.00 ns |   219.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   191.7 ns |  1,500.5 ns |    82.25 ns |   154.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   193.7 ns |  1,680.0 ns |    92.09 ns |   141.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 6,069.0 ns | 67,312.1 ns | 3,689.60 ns | 7,550.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 5,507.0 ns | 75,817.5 ns | 4,155.81 ns | 5,039.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,765.7 ns | 62,387.3 ns | 3,419.66 ns | 3,312.0 ns |      96 B |
