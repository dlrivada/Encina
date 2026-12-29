```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                      | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Allocated | Alloc Ratio |
|-------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Enforce, registered (compliant)&#39; | 2.445 μs | 0.3557 μs | 0.0195 μs |  1.00 |    1 | 0.1411 |   2.35 KB |        1.00 |
| &#39;Pipeline: Enforce, unregistered (blocked)&#39; | 2.589 μs | 0.0307 μs | 0.0017 μs |  1.06 |    1 | 0.1755 |   2.88 KB |        1.23 |
| &#39;Pipeline: WarnOnly mode&#39;                   | 2.380 μs | 0.2806 μs | 0.0154 μs |  0.97 |    1 | 0.1411 |   2.33 KB |        0.99 |
| &#39;Pipeline: No attribute (skip branch)&#39;      | 2.139 μs | 0.1621 μs | 0.0089 μs |  0.87 |    1 | 0.1373 |   2.29 KB |        0.97 |
