```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.38 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, adequate destination&#39;   | 5.452 μs | 0.6591 μs | 0.0361 μs |  1.00 |    0.00 |    2 | 0.2136 | 0.0534 |   3.59 KB |        1.00 |
| &#39;Pipeline: Block mode, non-adequate (blocked)&#39; | 8.171 μs | 1.2501 μs | 0.0685 μs |  1.50 |    0.01 |    3 | 0.3052 | 0.0763 |    5.1 KB |        1.42 |
| &#39;Pipeline: Warn mode, non-adequate&#39;            | 8.094 μs | 2.3642 μs | 0.1296 μs |  1.48 |    0.02 |    3 | 0.2747 | 0.0916 |    4.5 KB |        1.25 |
| &#39;Pipeline: Disabled mode (no validation)&#39;      | 2.651 μs | 0.6539 μs | 0.0358 μs |  0.49 |    0.01 |    1 | 0.1602 |      - |   2.64 KB |        0.74 |
| &#39;Pipeline: No attribute (skip branch)&#39;         | 2.675 μs | 1.3931 μs | 0.0764 μs |  0.49 |    0.01 |    1 | 0.1602 |      - |   2.64 KB |        0.74 |
