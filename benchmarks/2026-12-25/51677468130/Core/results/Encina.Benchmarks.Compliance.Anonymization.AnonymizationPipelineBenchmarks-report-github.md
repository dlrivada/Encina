```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.29GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                             | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, with [Anonymize] attribute&#39; | 2.272 μs | 0.0427 μs | 0.0613 μs | 2.257 μs |  1.00 |    0.00 |    3 | 0.1984 |   3.29 KB |        1.00 |
| &#39;Pipeline: Warn mode, with [Anonymize] attribute&#39;  | 2.308 μs | 0.0302 μs | 0.0434 μs | 2.314 μs |  1.02 |    0.03 |    3 | 0.1984 |    3.3 KB |        1.00 |
| &#39;Pipeline: Disabled mode (no transformation)&#39;      | 1.714 μs | 0.0472 μs | 0.0678 μs | 1.678 μs |  0.76 |    0.04 |    2 | 0.1602 |   2.63 KB |        0.80 |
| &#39;Pipeline: No attribute (skip branch)&#39;             | 1.589 μs | 0.0127 μs | 0.0182 μs | 1.590 μs |  0.70 |    0.02 |    1 | 0.1564 |   2.56 KB |        0.78 |
