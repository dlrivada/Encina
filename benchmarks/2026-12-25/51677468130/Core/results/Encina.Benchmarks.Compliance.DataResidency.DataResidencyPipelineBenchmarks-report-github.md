```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                        | Mean     | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------------- |---------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Pipeline: Block mode, allowed region&#39;        | 31.74 μs | 0.279 μs | 0.400 μs |  1.00 |    0.00 |    2 | 1.1597 | 0.2441 |  19.27 KB |        1.00 |
| &#39;Pipeline: Block mode, non-allowed (blocked)&#39; | 33.27 μs | 0.297 μs | 0.444 μs |  1.05 |    0.02 |    2 | 1.2207 | 0.1831 |  19.96 KB |        1.04 |
| &#39;Pipeline: Warn mode, non-allowed&#39;            | 32.48 μs | 0.161 μs | 0.231 μs |  1.02 |    0.01 |    2 | 1.2207 | 0.2441 |  20.11 KB |        1.04 |
| &#39;Pipeline: Disabled mode (no validation)&#39;     | 19.17 μs | 0.134 μs | 0.201 μs |  0.60 |    0.01 |    1 | 1.0681 | 0.0305 |  17.64 KB |        0.92 |
| &#39;Pipeline: No attribute (skip branch)&#39;        | 18.86 μs | 0.070 μs | 0.099 μs |  0.59 |    0.01 |    1 | 1.0681 | 0.0305 |  17.61 KB |        0.91 |
