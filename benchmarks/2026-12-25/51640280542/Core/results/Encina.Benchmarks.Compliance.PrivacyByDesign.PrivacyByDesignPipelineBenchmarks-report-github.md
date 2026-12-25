```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, compliant request&#39;       | 3.935 μs | 0.4115 μs | 0.0226 μs |  1.00 |    0.00 |    2 | 0.0305 |   3.05 KB |        1.00 |
| &#39;Pipeline: Block mode, non-compliant (blocked)&#39; | 7.667 μs | 1.8366 μs | 0.1007 μs |  1.95 |    0.02 |    3 | 0.0610 |   6.08 KB |        1.99 |
| &#39;Pipeline: Warn mode, non-compliant&#39;            | 7.681 μs | 2.1685 μs | 0.1189 μs |  1.95 |    0.03 |    3 | 0.0610 |   6.23 KB |        2.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;       | 2.375 μs | 0.0842 μs | 0.0046 μs |  0.60 |    0.00 |    1 | 0.0267 |    2.3 KB |        0.76 |
| &#39;Pipeline: No attribute (skip branch)&#39;          | 2.457 μs | 0.1344 μs | 0.0074 μs |  0.62 |    0.00 |    1 | 0.0267 |   2.29 KB |        0.75 |
