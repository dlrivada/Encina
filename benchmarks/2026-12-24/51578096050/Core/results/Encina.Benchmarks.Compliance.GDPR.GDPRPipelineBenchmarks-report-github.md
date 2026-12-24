```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.39GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.78 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                      | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|-------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Enforce, registered (compliant)&#39; | 2.395 μs | 0.3799 μs | 0.0208 μs |  1.00 |    0.00 |    1 | 0.0267 |   2.35 KB |        1.00 |
| &#39;Pipeline: Enforce, unregistered (blocked)&#39; | 2.504 μs | 0.1245 μs | 0.0068 μs |  1.05 |    0.01 |    1 | 0.0343 |   2.88 KB |        1.23 |
| &#39;Pipeline: WarnOnly mode&#39;                   | 2.384 μs | 0.7699 μs | 0.0422 μs |  1.00 |    0.02 |    1 | 0.0267 |   2.35 KB |        1.00 |
| &#39;Pipeline: No attribute (skip branch)&#39;      | 2.165 μs | 0.3231 μs | 0.0177 μs |  0.90 |    0.01 |    1 | 0.0267 |   2.29 KB |        0.97 |
