```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 3,328.0 ns | 58,124.8 ns | 3,186.02 ns | 1,802.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   164.0 ns |  1,826.8 ns |   100.13 ns |   170.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 2,694.0 ns | 57,962.0 ns | 3,177.09 ns | 1,002.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   130.0 ns |    965.4 ns |    52.92 ns |   150.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   133.7 ns |  1,112.8 ns |    60.99 ns |   121.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   133.7 ns |    582.8 ns |    31.94 ns |   121.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   116.7 ns |    862.2 ns |    47.26 ns |   100.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,827.7 ns | 57,799.1 ns | 3,168.16 ns | 1,302.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 2,840.7 ns | 59,344.4 ns | 3,252.87 ns | 1,161.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 2,497.0 ns | 55,825.2 ns | 3,059.97 ns |   981.0 ns |      96 B |
