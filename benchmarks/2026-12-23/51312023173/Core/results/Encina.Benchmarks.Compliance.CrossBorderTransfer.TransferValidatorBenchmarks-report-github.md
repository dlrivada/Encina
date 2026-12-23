```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.883 μs | 1.7795 μs | 0.0975 μs |  1.00 |    0.00 |    1 | 0.0591 | 0.0286 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 3.418 μs | 2.3761 μs | 0.1302 μs |  1.82 |    0.10 |    2 | 0.1068 | 0.0534 |    1832 B |        1.85 |
| &#39;Validate: SCC agreement&#39;                 | 5.328 μs | 3.6711 μs | 0.2012 μs |  2.83 |    0.16 |    3 | 0.1526 | 0.0763 |    2576 B |        2.60 |
| &#39;Validate: TIA (deep cascade)&#39;            | 6.237 μs | 1.8807 μs | 0.1031 μs |  3.32 |    0.16 |    3 | 0.1678 | 0.0839 |    2888 B |        2.91 |
| &#39;Validate: block (full cascade)&#39;          | 5.520 μs | 0.3511 μs | 0.0192 μs |  2.94 |    0.13 |    3 | 0.1755 | 0.0916 |    2936 B |        2.96 |
