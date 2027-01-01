```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean      | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |----------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, compliant request&#39;       |  4.861 μs | 0.5787 μs | 0.0317 μs |  1.00 |    0.00 |    2 | 0.1831 |   3.05 KB |        1.00 |
| &#39;Pipeline: Block mode, non-compliant (blocked)&#39; | 11.563 μs | 0.8397 μs | 0.0460 μs |  2.38 |    0.02 |    3 | 0.3662 |   6.08 KB |        1.99 |
| &#39;Pipeline: Warn mode, non-compliant&#39;            | 11.446 μs | 1.2821 μs | 0.0703 μs |  2.35 |    0.02 |    3 | 0.3662 |   6.23 KB |        2.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;       |  3.093 μs | 0.1463 μs | 0.0080 μs |  0.64 |    0.00 |    1 | 0.1373 |    2.3 KB |        0.76 |
| &#39;Pipeline: No attribute (skip branch)&#39;          |  3.158 μs | 0.4849 μs | 0.0266 μs |  0.65 |    0.01 |    1 | 0.1373 |   2.29 KB |        0.75 |
