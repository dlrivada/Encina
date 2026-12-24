```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                      | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Allocated | Alloc Ratio |
|-------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|----------:|------------:|
| &#39;Pipeline: Enforce, registered (compliant)&#39; | 3.636 μs | 0.3351 μs | 0.0184 μs |  1.00 |    1 | 0.0954 |   2.35 KB |        1.00 |
| &#39;Pipeline: Enforce, unregistered (blocked)&#39; | 3.838 μs | 0.2204 μs | 0.0121 μs |  1.06 |    1 | 0.1144 |   2.88 KB |        1.23 |
| &#39;Pipeline: WarnOnly mode&#39;                   | 3.469 μs | 0.2880 μs | 0.0158 μs |  0.95 |    1 | 0.0954 |   2.35 KB |        1.00 |
| &#39;Pipeline: No attribute (skip branch)&#39;      | 3.163 μs | 0.6753 μs | 0.0370 μs |  0.87 |    1 | 0.0916 |   2.29 KB |        0.97 |
