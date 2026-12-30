```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                      | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Allocated | Alloc Ratio |
|-------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Enforce, registered (compliant)&#39; | 2.805 μs | 0.0976 μs | 0.0054 μs |  1.00 |    1 | 0.0267 |   2.35 KB |        1.00 |
| &#39;Pipeline: Enforce, unregistered (blocked)&#39; | 2.850 μs | 0.2857 μs | 0.0157 μs |  1.02 |    1 | 0.0343 |   2.88 KB |        1.23 |
| &#39;Pipeline: WarnOnly mode&#39;                   | 2.604 μs | 0.1560 μs | 0.0086 μs |  0.93 |    1 | 0.0267 |   2.33 KB |        0.99 |
| &#39;Pipeline: No attribute (skip branch)&#39;      | 2.314 μs | 0.2771 μs | 0.0152 μs |  0.82 |    1 | 0.0267 |   2.29 KB |        0.97 |
