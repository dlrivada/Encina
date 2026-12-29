```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 2.446 μs | 0.3379 μs | 0.0185 μs |  1.00 |    0.00 |    1 | 0.0572 | 0.0267 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 4.267 μs | 4.3462 μs | 0.2382 μs |  1.74 |    0.09 |    2 | 0.1068 | 0.0534 |    1832 B |        1.85 |
| &#39;Validate: SCC agreement&#39;                 | 6.266 μs | 4.4315 μs | 0.2429 μs |  2.56 |    0.09 |    3 | 0.1526 | 0.0763 |    2576 B |        2.60 |
| &#39;Validate: TIA (deep cascade)&#39;            | 6.295 μs | 0.6991 μs | 0.0383 μs |  2.57 |    0.02 |    3 | 0.1678 | 0.0839 |    2888 B |        2.91 |
| &#39;Validate: block (full cascade)&#39;          | 6.097 μs | 2.9411 μs | 0.1612 μs |  2.49 |    0.06 |    3 | 0.1755 | 0.0916 |    2936 B |        2.96 |
