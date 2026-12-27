```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.74GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.27 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                          | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, compliant request&#39;       | 3.042 μs | 0.0545 μs | 0.0799 μs | 3.097 μs |  1.00 |    0.00 |    2 | 0.0343 |   3.05 KB |        1.00 |
| &#39;Pipeline: Block mode, non-compliant (blocked)&#39; | 5.960 μs | 0.0357 μs | 0.0523 μs | 5.977 μs |  1.96 |    0.05 |    3 | 0.0687 |   6.08 KB |        1.99 |
| &#39;Pipeline: Warn mode, non-compliant&#39;            | 5.949 μs | 0.0348 μs | 0.0499 μs | 5.959 μs |  1.96 |    0.05 |    3 | 0.0687 |   6.23 KB |        2.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;       | 1.779 μs | 0.0114 μs | 0.0170 μs | 1.779 μs |  0.59 |    0.02 |    1 | 0.0267 |    2.3 KB |        0.76 |
| &#39;Pipeline: No attribute (skip branch)&#39;          | 1.804 μs | 0.0078 μs | 0.0117 μs | 1.804 μs |  0.59 |    0.02 |    1 | 0.0267 |   2.29 KB |        0.75 |
