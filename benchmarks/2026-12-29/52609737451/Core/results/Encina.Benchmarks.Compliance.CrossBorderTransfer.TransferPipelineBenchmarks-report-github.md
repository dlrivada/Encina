```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, adequate destination&#39;   | 4.463 μs | 5.3544 μs | 0.2935 μs |  1.00 |    0.00 |    2 | 0.2136 | 0.0534 |   3.59 KB |        1.00 |
| &#39;Pipeline: Block mode, non-adequate (blocked)&#39; | 6.964 μs | 8.3107 μs | 0.4555 μs |  1.56 |    0.13 |    3 | 0.3052 | 0.0763 |    5.1 KB |        1.42 |
| &#39;Pipeline: Warn mode, non-adequate&#39;            | 6.296 μs | 0.4921 μs | 0.0270 μs |  1.41 |    0.08 |    3 | 0.2747 | 0.0916 |    4.5 KB |        1.25 |
| &#39;Pipeline: Disabled mode (no validation)&#39;      | 1.976 μs | 1.1982 μs | 0.0657 μs |  0.44 |    0.03 |    1 | 0.1602 |      - |   2.64 KB |        0.74 |
| &#39;Pipeline: No attribute (skip branch)&#39;         | 1.971 μs | 0.3079 μs | 0.0169 μs |  0.44 |    0.03 |    1 | 0.1602 |      - |   2.64 KB |        0.74 |
