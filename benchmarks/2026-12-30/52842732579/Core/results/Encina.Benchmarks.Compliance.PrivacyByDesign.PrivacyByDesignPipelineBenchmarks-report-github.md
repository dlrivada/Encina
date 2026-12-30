```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, compliant request&#39;       | 3.489 μs | 0.2161 μs | 0.0118 μs |  1.00 |    0.00 |    2 | 0.1831 |   3.05 KB |        1.00 |
| &#39;Pipeline: Block mode, non-compliant (blocked)&#39; | 7.087 μs | 0.1579 μs | 0.0087 μs |  2.03 |    0.01 |    3 | 0.3662 |   6.08 KB |        1.99 |
| &#39;Pipeline: Warn mode, non-compliant&#39;            | 6.956 μs | 1.1263 μs | 0.0617 μs |  1.99 |    0.02 |    3 | 0.3738 |   6.23 KB |        2.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;       | 2.279 μs | 0.1535 μs | 0.0084 μs |  0.65 |    0.00 |    1 | 0.1373 |    2.3 KB |        0.76 |
| &#39;Pipeline: No attribute (skip branch)&#39;          | 2.271 μs | 0.3752 μs | 0.0206 μs |  0.65 |    0.01 |    1 | 0.1373 |   2.29 KB |        0.75 |
