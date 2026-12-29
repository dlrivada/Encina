```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, with [Anonymize] attribute&#39; | 4.544 μs | 0.1589 μs | 0.0087 μs |  1.00 |    2 | 0.1984 |   3.29 KB |        1.00 |
| &#39;Pipeline: Warn mode, with [Anonymize] attribute&#39;  | 4.603 μs | 0.4138 μs | 0.0227 μs |  1.01 |    2 | 0.1984 |    3.3 KB |        1.00 |
| &#39;Pipeline: Disabled mode (no transformation)&#39;      | 3.426 μs | 0.2362 μs | 0.0129 μs |  0.75 |    1 | 0.1602 |   2.63 KB |        0.80 |
| &#39;Pipeline: No attribute (skip branch)&#39;             | 3.305 μs | 0.3108 μs | 0.0170 μs |  0.73 |    1 | 0.1564 |   2.56 KB |        0.78 |
