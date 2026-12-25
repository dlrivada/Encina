```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.27 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                      | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|-------------------------------------------- |---------:|----------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Enforce, registered (compliant)&#39; | 2.072 μs | 0.0321 μs | 0.0471 μs | 2.109 μs |  1.00 |    0.00 |    2 | 0.0267 |   2.35 KB |        1.00 |
| &#39;Pipeline: Enforce, unregistered (blocked)&#39; | 2.215 μs | 0.0241 μs | 0.0338 μs | 2.237 μs |  1.07 |    0.03 |    3 | 0.0343 |   2.88 KB |        1.23 |
| &#39;Pipeline: WarnOnly mode&#39;                   | 2.018 μs | 0.0144 μs | 0.0215 μs | 2.013 μs |  0.97 |    0.02 |    2 | 0.0267 |   2.33 KB |        0.99 |
| &#39;Pipeline: No attribute (skip branch)&#39;      | 1.822 μs | 0.0208 μs | 0.0299 μs | 1.799 μs |  0.88 |    0.02 |    1 | 0.0267 |   2.29 KB |        0.97 |
