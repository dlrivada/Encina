```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.03 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev      | Median      | Allocated |
|--------------------------------------- |-----------:|-------------:|------------:|------------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 3,951.7 ns |  50,758.5 ns | 2,782.24 ns | 2,385.00 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   530.0 ns |   4,025.0 ns |   220.63 ns |   640.00 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,644.7 ns |  74,959.2 ns | 4,108.76 ns | 1,293.00 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   129.3 ns |   1,186.6 ns |    65.04 ns |    99.00 ns |         - |
| &#39;Read HasIntent&#39;                       |   376.0 ns |   5,666.9 ns |   310.62 ns |   249.00 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   246.7 ns |     546.2 ns |    29.94 ns |   233.00 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   196.3 ns |     754.5 ns |    41.36 ns |   206.00 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,860.0 ns | 118,666.9 ns | 6,504.54 ns | 1,520.00 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,746.7 ns |  64,979.0 ns | 3,561.72 ns | 3,130.00 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,207.7 ns |  55,254.1 ns | 3,028.66 ns | 2,679.00 ns |      96 B |
