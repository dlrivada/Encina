```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                      | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|-------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Enforce, registered (compliant)&#39; | 2.507 μs | 1.0048 μs | 0.0551 μs |  1.00 |    0.00 |    1 | 0.1411 |   2.35 KB |        1.00 |
| &#39;Pipeline: Enforce, unregistered (blocked)&#39; | 2.739 μs | 0.5533 μs | 0.0303 μs |  1.09 |    0.02 |    1 | 0.1755 |   2.88 KB |        1.23 |
| &#39;Pipeline: WarnOnly mode&#39;                   | 2.404 μs | 0.4578 μs | 0.0251 μs |  0.96 |    0.02 |    1 | 0.1411 |   2.33 KB |        0.99 |
| &#39;Pipeline: No attribute (skip branch)&#39;      | 2.169 μs | 0.4486 μs | 0.0246 μs |  0.87 |    0.02 |    1 | 0.1373 |   2.29 KB |        0.97 |
