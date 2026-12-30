```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.22 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, adequate destination&#39;   | 5.352 μs | 2.0542 μs | 0.1126 μs |  1.00 |    0.00 |    2 | 0.0381 | 0.0305 |   3.59 KB |        1.00 |
| &#39;Pipeline: Block mode, non-adequate (blocked)&#39; | 7.970 μs | 3.4699 μs | 0.1902 μs |  1.49 |    0.04 |    3 | 0.0610 | 0.0458 |    5.1 KB |        1.42 |
| &#39;Pipeline: Warn mode, non-adequate&#39;            | 8.054 μs | 1.3095 μs | 0.0718 μs |  1.51 |    0.03 |    3 | 0.0534 | 0.0458 |    4.5 KB |        1.25 |
| &#39;Pipeline: Disabled mode (no validation)&#39;      | 2.195 μs | 0.0581 μs | 0.0032 μs |  0.41 |    0.01 |    1 | 0.0305 |      - |   2.64 KB |        0.74 |
| &#39;Pipeline: No attribute (skip branch)&#39;         | 2.165 μs | 0.1275 μs | 0.0070 μs |  0.40 |    0.01 |    1 | 0.0305 |      - |   2.64 KB |        0.74 |
