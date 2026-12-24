```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean      | Error     | StdDev    | Ratio | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |----------:|----------:|----------:|------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, compliant request&#39;       |  4.695 μs | 0.1889 μs | 0.0104 μs |  1.00 |    2 | 0.1831 |   3.05 KB |        1.00 |
| &#39;Pipeline: Block mode, non-compliant (blocked)&#39; | 11.649 μs | 1.1759 μs | 0.0645 μs |  2.48 |    3 | 0.3662 |   6.08 KB |        1.99 |
| &#39;Pipeline: Warn mode, non-compliant&#39;            | 11.218 μs | 0.8155 μs | 0.0447 μs |  2.39 |    3 | 0.3662 |   6.23 KB |        2.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;       |  3.086 μs | 0.7657 μs | 0.0420 μs |  0.66 |    1 | 0.1373 |    2.3 KB |        0.76 |
| &#39;Pipeline: No attribute (skip branch)&#39;          |  3.110 μs | 0.4941 μs | 0.0271 μs |  0.66 |    1 | 0.1373 |   2.29 KB |        0.75 |
