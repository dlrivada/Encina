```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.90GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, adequate destination&#39;   | 4.162 μs | 2.3849 μs | 0.1307 μs |  1.00 |    0.00 |    2 | 0.2136 | 0.0534 |   3.59 KB |        1.00 |
| &#39;Pipeline: Block mode, non-adequate (blocked)&#39; | 6.054 μs | 2.7212 μs | 0.1492 μs |  1.46 |    0.05 |    3 | 0.3052 | 0.0763 |    5.1 KB |        1.42 |
| &#39;Pipeline: Warn mode, non-adequate&#39;            | 5.588 μs | 3.3889 μs | 0.1858 μs |  1.34 |    0.05 |    3 | 0.2747 | 0.0916 |    4.5 KB |        1.25 |
| &#39;Pipeline: Disabled mode (no validation)&#39;      | 1.969 μs | 0.3143 μs | 0.0172 μs |  0.47 |    0.01 |    1 | 0.1602 |      - |   2.64 KB |        0.74 |
| &#39;Pipeline: No attribute (skip branch)&#39;         | 2.001 μs | 0.2655 μs | 0.0146 μs |  0.48 |    0.01 |    1 | 0.1602 |      - |   2.64 KB |        0.74 |
