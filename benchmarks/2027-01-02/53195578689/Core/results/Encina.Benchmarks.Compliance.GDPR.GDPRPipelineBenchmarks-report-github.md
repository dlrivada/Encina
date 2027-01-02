```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                      | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|-------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Enforce, registered (compliant)&#39; | 1.765 μs | 0.7490 μs | 0.0411 μs |  1.00 |    0.00 |    1 | 0.1431 |   2.35 KB |        1.00 |
| &#39;Pipeline: Enforce, unregistered (blocked)&#39; | 1.866 μs | 0.4134 μs | 0.0227 μs |  1.06 |    0.02 |    1 | 0.1755 |   2.88 KB |        1.23 |
| &#39;Pipeline: WarnOnly mode&#39;                   | 1.780 μs | 0.0809 μs | 0.0044 μs |  1.01 |    0.02 |    1 | 0.1411 |   2.33 KB |        0.99 |
| &#39;Pipeline: No attribute (skip branch)&#39;      | 1.612 μs | 0.7317 μs | 0.0401 μs |  0.91 |    0.03 |    1 | 0.1392 |   2.29 KB |        0.97 |
