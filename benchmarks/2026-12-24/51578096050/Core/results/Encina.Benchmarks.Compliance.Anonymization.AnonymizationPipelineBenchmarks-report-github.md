```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, with [Anonymize] attribute&#39; | 1.888 μs | 0.1437 μs | 0.0079 μs |  1.00 |    1 | 0.0305 |   2.57 KB |        1.00 |
| &#39;Pipeline: Warn mode, with [Anonymize] attribute&#39;  | 1.862 μs | 0.0113 μs | 0.0006 μs |  0.99 |    1 | 0.0305 |   2.57 KB |        1.00 |
| &#39;Pipeline: Disabled mode (no transformation)&#39;      | 1.888 μs | 0.1897 μs | 0.0104 μs |  1.00 |    1 | 0.0305 |   2.57 KB |        1.00 |
| &#39;Pipeline: No attribute (skip branch)&#39;             | 1.892 μs | 0.0657 μs | 0.0036 μs |  1.00 |    1 | 0.0305 |   2.56 KB |        1.00 |
