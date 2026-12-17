```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.25 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error    | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|---------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.927 μs | 2.358 μs | 0.1293 μs |  1.00 |    0.00 |    1 | 0.0591 | 0.0286 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 3.289 μs | 1.211 μs | 0.0664 μs |  1.71 |    0.10 |    2 | 0.1068 | 0.0534 |    1832 B |        1.85 |
| &#39;Validate: SCC agreement&#39;                 | 4.847 μs | 2.579 μs | 0.1413 μs |  2.52 |    0.15 |    3 | 0.1526 | 0.0763 |    2576 B |        2.60 |
| &#39;Validate: TIA (deep cascade)&#39;            | 5.310 μs | 3.044 μs | 0.1669 μs |  2.76 |    0.17 |    3 | 0.1678 | 0.0839 |    2888 B |        2.91 |
| &#39;Validate: block (full cascade)&#39;          | 4.908 μs | 1.216 μs | 0.0667 μs |  2.55 |    0.15 |    3 | 0.1755 | 0.0916 |    2936 B |        2.96 |
