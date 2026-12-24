```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, with [Anonymize] attribute&#39; | 2.233 μs | 1.3039 μs | 0.0715 μs |  1.00 |    0.00 |    1 | 0.0305 |   2.57 KB |        1.00 |
| &#39;Pipeline: Warn mode, with [Anonymize] attribute&#39;  | 2.185 μs | 0.9629 μs | 0.0528 μs |  0.98 |    0.03 |    1 | 0.0305 |   2.57 KB |        1.00 |
| &#39;Pipeline: Disabled mode (no transformation)&#39;      | 2.261 μs | 0.2642 μs | 0.0145 μs |  1.01 |    0.03 |    1 | 0.0305 |   2.57 KB |        1.00 |
| &#39;Pipeline: No attribute (skip branch)&#39;             | 2.260 μs | 0.4425 μs | 0.0243 μs |  1.01 |    0.03 |    1 | 0.0305 |   2.56 KB |        1.00 |
