```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, with [Anonymize] attribute&#39; | 3.615 μs | 0.1575 μs | 0.0086 μs |  1.00 |    2 | 0.0381 |   3.29 KB |        1.00 |
| &#39;Pipeline: Warn mode, with [Anonymize] attribute&#39;  | 3.568 μs | 0.3160 μs | 0.0173 μs |  0.99 |    2 | 0.0381 |    3.3 KB |        1.00 |
| &#39;Pipeline: Disabled mode (no transformation)&#39;      | 2.673 μs | 0.2249 μs | 0.0123 μs |  0.74 |    1 | 0.0305 |   2.63 KB |        0.80 |
| &#39;Pipeline: No attribute (skip branch)&#39;             | 2.555 μs | 0.1011 μs | 0.0055 μs |  0.71 |    1 | 0.0305 |   2.56 KB |        0.78 |
