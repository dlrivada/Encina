```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,411.7 ns | 78,909.4 ns | 4,325.29 ns | 3,005.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   180.3 ns |    310.9 ns |    17.04 ns |   171.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 5,287.7 ns | 86,753.8 ns | 4,755.27 ns | 3,225.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   187.7 ns |    557.4 ns |    30.55 ns |   181.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   244.0 ns |    372.5 ns |    20.42 ns |   251.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   173.7 ns |    822.0 ns |    45.06 ns |   171.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   207.3 ns |  1,004.3 ns |    55.05 ns |   210.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,967.3 ns | 79,988.3 ns | 4,384.43 ns | 2,884.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,930.7 ns | 83,185.0 ns | 4,559.65 ns | 2,594.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,834.0 ns | 84,933.0 ns | 4,655.47 ns | 2,604.0 ns |      96 B |
