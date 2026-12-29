```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, compliant request&#39;       | 2.436 μs | 1.0186 μs | 0.0558 μs |  1.00 |    0.00 |    2 | 0.1831 |   3.05 KB |        1.00 |
| &#39;Pipeline: Block mode, non-compliant (blocked)&#39; | 4.629 μs | 0.3821 μs | 0.0209 μs |  1.90 |    0.04 |    3 | 0.3662 |   6.08 KB |        1.99 |
| &#39;Pipeline: Warn mode, non-compliant&#39;            | 4.768 μs | 1.2459 μs | 0.0683 μs |  1.96 |    0.05 |    3 | 0.3738 |   6.23 KB |        2.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;       | 1.656 μs | 0.8513 μs | 0.0467 μs |  0.68 |    0.02 |    1 | 0.1392 |    2.3 KB |        0.76 |
| &#39;Pipeline: No attribute (skip branch)&#39;          | 1.681 μs | 0.2939 μs | 0.0161 μs |  0.69 |    0.01 |    1 | 0.1392 |   2.29 KB |        0.75 |
