```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                      | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Allocated | Alloc Ratio |
|-------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Enforce, registered (compliant)&#39; | 1.961 μs | 0.0503 μs | 0.0028 μs |  1.00 |    1 | 0.0267 |   2.35 KB |        1.00 |
| &#39;Pipeline: Enforce, unregistered (blocked)&#39; | 2.097 μs | 0.5034 μs | 0.0276 μs |  1.07 |    1 | 0.0343 |   2.88 KB |        1.23 |
| &#39;Pipeline: WarnOnly mode&#39;                   | 1.849 μs | 0.2072 μs | 0.0114 μs |  0.94 |    1 | 0.0267 |   2.33 KB |        0.99 |
| &#39;Pipeline: No attribute (skip branch)&#39;      | 1.695 μs | 0.3618 μs | 0.0198 μs |  0.86 |    1 | 0.0267 |   2.29 KB |        0.97 |
