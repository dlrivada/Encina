```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 2.405 μs | 0.1455 μs | 0.0080 μs |  1.00 |    0.00 |    1 | 0.0572 | 0.0267 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 4.356 μs | 7.8394 μs | 0.4297 μs |  1.81 |    0.15 |    2 | 0.1068 | 0.0534 |    1832 B |        1.85 |
| &#39;Validate: SCC agreement&#39;                 | 6.306 μs | 2.3122 μs | 0.1267 μs |  2.62 |    0.05 |    3 | 0.1526 | 0.0763 |    2576 B |        2.60 |
| &#39;Validate: TIA (deep cascade)&#39;            | 7.105 μs | 8.1810 μs | 0.4484 μs |  2.95 |    0.16 |    3 | 0.1678 | 0.0839 |    2888 B |        2.91 |
| &#39;Validate: block (full cascade)&#39;          | 6.862 μs | 2.0555 μs | 0.1127 μs |  2.85 |    0.04 |    3 | 0.1755 | 0.0916 |    2936 B |        2.96 |
