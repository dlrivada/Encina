```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.19 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean     | Error    | StdDev   | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------------- |---------:|---------:|---------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, allowed region&#39;        | 19.45 μs | 3.378 μs | 0.185 μs |  1.00 |    2 | 0.2136 | 0.0305 |  19.27 KB |        1.00 |
| &#39;Pipeline: Block mode, non-allowed (blocked)&#39; | 21.49 μs | 1.663 μs | 0.091 μs |  1.11 |    2 | 0.2441 | 0.0610 |  19.95 KB |        1.04 |
| &#39;Pipeline: Warn mode, non-allowed&#39;            | 18.85 μs | 1.323 μs | 0.073 μs |  0.97 |    2 | 0.2441 | 0.0610 |   20.1 KB |        1.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;     | 11.02 μs | 0.500 μs | 0.027 μs |  0.57 |    1 | 0.2136 |      - |  17.64 KB |        0.92 |
| &#39;Pipeline: No attribute (skip branch)&#39;        | 10.90 μs | 0.196 μs | 0.011 μs |  0.56 |    1 | 0.2136 |      - |  17.61 KB |        0.91 |
