```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, compliant request&#39;       | 2.884 μs | 0.3480 μs | 0.0191 μs |  1.00 |    0.00 |    2 | 0.0343 |   3.05 KB |        1.00 |
| &#39;Pipeline: Block mode, non-compliant (blocked)&#39; | 5.773 μs | 1.5213 μs | 0.0834 μs |  2.00 |    0.03 |    3 | 0.0687 |   6.08 KB |        1.99 |
| &#39;Pipeline: Warn mode, non-compliant&#39;            | 5.793 μs | 0.7877 μs | 0.0432 μs |  2.01 |    0.02 |    3 | 0.0687 |   6.23 KB |        2.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;       | 1.748 μs | 0.5408 μs | 0.0296 μs |  0.61 |    0.01 |    1 | 0.0267 |    2.3 KB |        0.76 |
| &#39;Pipeline: No attribute (skip branch)&#39;          | 1.800 μs | 0.0820 μs | 0.0045 μs |  0.62 |    0.00 |    1 | 0.0267 |   2.29 KB |        0.75 |
