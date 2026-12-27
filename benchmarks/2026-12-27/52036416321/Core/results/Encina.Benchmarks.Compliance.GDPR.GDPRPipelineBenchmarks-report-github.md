```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                      | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|-------------------------------------------- |---------:|----------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Enforce, registered (compliant)&#39; | 3.552 μs | 0.0376 μs | 0.0551 μs | 3.585 μs |  1.00 |    0.00 |    3 | 0.1411 |   2.35 KB |        1.00 |
| &#39;Pipeline: Enforce, unregistered (blocked)&#39; | 3.760 μs | 0.0382 μs | 0.0559 μs | 3.731 μs |  1.06 |    0.02 |    4 | 0.1755 |   2.88 KB |        1.23 |
| &#39;Pipeline: WarnOnly mode&#39;                   | 3.392 μs | 0.0151 μs | 0.0217 μs | 3.395 μs |  0.96 |    0.02 |    2 | 0.1411 |   2.33 KB |        0.99 |
| &#39;Pipeline: No attribute (skip branch)&#39;      | 3.113 μs | 0.0215 μs | 0.0316 μs | 3.123 μs |  0.88 |    0.02 |    1 | 0.1373 |   2.29 KB |        0.97 |
