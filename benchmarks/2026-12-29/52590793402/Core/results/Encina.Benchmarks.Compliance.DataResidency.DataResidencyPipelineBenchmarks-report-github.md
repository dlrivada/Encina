```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean     | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------------- |---------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, allowed region&#39;        | 30.43 μs | 1.464 μs | 0.080 μs |  1.00 |    0.00 |    2 | 1.1597 | 0.2441 |  19.27 KB |        1.00 |
| &#39;Pipeline: Block mode, non-allowed (blocked)&#39; | 33.31 μs | 1.211 μs | 0.066 μs |  1.09 |    0.00 |    2 | 1.2207 | 0.1831 |  19.96 KB |        1.04 |
| &#39;Pipeline: Warn mode, non-allowed&#39;            | 33.80 μs | 3.670 μs | 0.201 μs |  1.11 |    0.01 |    2 | 1.2207 | 0.1831 |  20.11 KB |        1.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;     | 19.66 μs | 0.772 μs | 0.042 μs |  0.65 |    0.00 |    1 | 1.0681 | 0.0305 |  17.64 KB |        0.92 |
| &#39;Pipeline: No attribute (skip branch)&#39;        | 19.36 μs | 9.776 μs | 0.536 μs |  0.64 |    0.02 |    1 | 1.0681 | 0.0305 |  17.61 KB |        0.91 |
