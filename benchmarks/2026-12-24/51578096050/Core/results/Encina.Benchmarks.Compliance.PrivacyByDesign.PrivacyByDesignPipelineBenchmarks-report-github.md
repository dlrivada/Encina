```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean      | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |----------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, compliant request&#39;       |  4.919 μs | 0.5474 μs | 0.0300 μs |  1.00 |    0.00 |    2 | 0.1831 |   3.05 KB |        1.00 |
| &#39;Pipeline: Block mode, non-compliant (blocked)&#39; | 11.840 μs | 0.6551 μs | 0.0359 μs |  2.41 |    0.01 |    3 | 0.3662 |   6.08 KB |        1.99 |
| &#39;Pipeline: Warn mode, non-compliant&#39;            | 11.171 μs | 2.2322 μs | 0.1224 μs |  2.27 |    0.02 |    3 | 0.3662 |   6.23 KB |        2.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;       |  3.080 μs | 0.1512 μs | 0.0083 μs |  0.63 |    0.00 |    1 | 0.1373 |    2.3 KB |        0.76 |
| &#39;Pipeline: No attribute (skip branch)&#39;          |  3.104 μs | 0.1166 μs | 0.0064 μs |  0.63 |    0.00 |    1 | 0.1373 |   2.29 KB |        0.75 |
