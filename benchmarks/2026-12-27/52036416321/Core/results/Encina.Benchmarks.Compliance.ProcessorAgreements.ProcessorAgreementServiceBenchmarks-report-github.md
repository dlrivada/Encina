```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.86GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;HasValidDPA (pipeline hot-path)&#39;         | 1.365 μs | 0.0340 μs | 0.0509 μs |  1.00 |    0.00 |    3 | 0.0134 | 0.0114 |     384 B |        1.00 |
| &#39;ValidateDPA (detailed compliance check)&#39; | 1.419 μs | 0.0242 μs | 0.0362 μs |  1.04 |    0.05 |    3 | 0.0153 | 0.0134 |     456 B |        1.19 |
| &#39;GetDPA by ID (cached read)&#39;              | 1.206 μs | 0.0226 μs | 0.0338 μs |  0.88 |    0.04 |    2 | 0.0153 | 0.0134 |     456 B |        1.19 |
| &#39;GetActiveDPA by processor ID&#39;            | 1.242 μs | 0.0317 μs | 0.0474 μs |  0.91 |    0.05 |    2 | 0.0153 | 0.0134 |     456 B |        1.19 |
| &#39;GetExpiringDPAs (filtered scan)&#39;         | 1.010 μs | 0.0181 μs | 0.0266 μs |  0.74 |    0.03 |    1 | 0.0153 | 0.0134 |     416 B |        1.08 |
