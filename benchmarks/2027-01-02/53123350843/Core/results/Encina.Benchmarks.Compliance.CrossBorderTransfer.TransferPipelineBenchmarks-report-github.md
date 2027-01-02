```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.95GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean      | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |----------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, adequate destination&#39;   |  7.898 μs | 1.3508 μs | 0.0740 μs |  1.00 |    2 | 0.2136 | 0.0610 |   3.59 KB |        1.00 |
| &#39;Pipeline: Block mode, non-adequate (blocked)&#39; | 11.394 μs | 1.3804 μs | 0.0757 μs |  1.44 |    3 | 0.3052 | 0.0763 |    5.1 KB |        1.42 |
| &#39;Pipeline: Warn mode, non-adequate&#39;            | 10.661 μs | 0.7457 μs | 0.0409 μs |  1.35 |    3 | 0.2747 | 0.0916 |    4.5 KB |        1.25 |
| &#39;Pipeline: Disabled mode (no validation)&#39;      |  3.584 μs | 0.0839 μs | 0.0046 μs |  0.45 |    1 | 0.1602 |      - |   2.64 KB |        0.74 |
| &#39;Pipeline: No attribute (skip branch)&#39;         |  3.467 μs | 0.2204 μs | 0.0121 μs |  0.44 |    1 | 0.1602 |      - |   2.64 KB |        0.74 |
