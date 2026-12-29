```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.4 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, compliant request&#39;       | 3.219 μs | 0.6771 μs | 0.0371 μs |  1.00 |    0.00 |    2 | 0.0343 |   3.05 KB |        1.00 |
| &#39;Pipeline: Block mode, non-compliant (blocked)&#39; | 6.492 μs | 0.5031 μs | 0.0276 μs |  2.02 |    0.02 |    3 | 0.0687 |   6.08 KB |        1.99 |
| &#39;Pipeline: Warn mode, non-compliant&#39;            | 6.332 μs | 2.2059 μs | 0.1209 μs |  1.97 |    0.04 |    3 | 0.0687 |   6.23 KB |        2.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;       | 1.939 μs | 0.2355 μs | 0.0129 μs |  0.60 |    0.01 |    1 | 0.0267 |    2.3 KB |        0.76 |
| &#39;Pipeline: No attribute (skip branch)&#39;          | 1.974 μs | 0.0360 μs | 0.0020 μs |  0.61 |    0.01 |    1 | 0.0267 |   2.29 KB |        0.75 |
