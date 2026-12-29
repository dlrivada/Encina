```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean     | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------------- |---------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, allowed region&#39;        | 18.34 μs | 6.567 μs | 0.360 μs |  1.00 |    0.00 |    2 | 1.1597 | 0.2441 |  19.27 KB |        1.00 |
| &#39;Pipeline: Block mode, non-allowed (blocked)&#39; | 18.86 μs | 3.911 μs | 0.214 μs |  1.03 |    0.02 |    2 | 1.2207 | 0.2136 |  19.96 KB |        1.04 |
| &#39;Pipeline: Warn mode, non-allowed&#39;            | 18.86 μs | 2.816 μs | 0.154 μs |  1.03 |    0.02 |    2 | 1.2207 | 0.1831 |  20.11 KB |        1.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;     | 12.59 μs | 2.154 μs | 0.118 μs |  0.69 |    0.01 |    1 | 1.0681 | 0.0305 |  17.64 KB |        0.92 |
| &#39;Pipeline: No attribute (skip branch)&#39;        | 12.57 μs | 0.311 μs | 0.017 μs |  0.69 |    0.01 |    1 | 1.0681 | 0.0305 |  17.61 KB |        0.91 |
