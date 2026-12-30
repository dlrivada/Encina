```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.36GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.08 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, with [Anonymize] attribute&#39; | 2.405 μs | 0.6417 μs | 0.0352 μs |  1.00 |    0.00 |    2 | 0.1984 |   3.29 KB |        1.00 |
| &#39;Pipeline: Warn mode, with [Anonymize] attribute&#39;  | 2.344 μs | 0.4616 μs | 0.0253 μs |  0.97 |    0.02 |    2 | 0.1984 |    3.3 KB |        1.00 |
| &#39;Pipeline: Disabled mode (no transformation)&#39;      | 1.797 μs | 0.6820 μs | 0.0374 μs |  0.75 |    0.02 |    1 | 0.1602 |   2.63 KB |        0.80 |
| &#39;Pipeline: No attribute (skip branch)&#39;             | 1.678 μs | 0.8311 μs | 0.0456 μs |  0.70 |    0.02 |    1 | 0.1564 |   2.56 KB |        0.78 |
