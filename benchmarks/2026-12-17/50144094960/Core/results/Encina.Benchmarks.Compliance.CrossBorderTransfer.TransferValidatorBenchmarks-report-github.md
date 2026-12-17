```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.451 μs | 1.5091 μs | 0.0827 μs |  1.00 |    0.00 |    1 | 0.0591 | 0.0286 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 2.907 μs | 0.6692 μs | 0.0367 μs |  2.01 |    0.10 |    2 | 0.1068 | 0.0534 |    1832 B |        1.85 |
| &#39;Validate: SCC agreement&#39;                 | 4.273 μs | 1.7017 μs | 0.0933 μs |  2.95 |    0.16 |    3 | 0.1526 | 0.0763 |    2576 B |        2.60 |
| &#39;Validate: TIA (deep cascade)&#39;            | 5.033 μs | 1.9699 μs | 0.1080 μs |  3.48 |    0.18 |    3 | 0.1678 | 0.0839 |    2888 B |        2.91 |
| &#39;Validate: block (full cascade)&#39;          | 4.808 μs | 1.6338 μs | 0.0896 μs |  3.32 |    0.17 |    3 | 0.1755 | 0.0916 |    2936 B |        2.96 |
