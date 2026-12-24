```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean     | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------------- |---------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, allowed region&#39;        | 19.22 μs |  6.972 μs | 0.382 μs |  1.00 |    0.00 |    2 | 0.2136 | 0.0305 |  19.27 KB |        1.00 |
| &#39;Pipeline: Block mode, non-allowed (blocked)&#39; | 20.89 μs | 15.148 μs | 0.830 μs |  1.09 |    0.04 |    2 | 0.2441 | 0.0610 |  19.95 KB |        1.04 |
| &#39;Pipeline: Warn mode, non-allowed&#39;            | 18.93 μs |  4.737 μs | 0.260 μs |  0.99 |    0.02 |    2 | 0.2441 | 0.0610 |   20.1 KB |        1.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;     | 10.72 μs |  0.190 μs | 0.010 μs |  0.56 |    0.01 |    1 | 0.2136 |      - |  17.64 KB |        0.92 |
| &#39;Pipeline: No attribute (skip branch)&#39;        | 10.70 μs |  1.896 μs | 0.104 μs |  0.56 |    0.01 |    1 | 0.2136 |      - |  17.61 KB |        0.91 |
