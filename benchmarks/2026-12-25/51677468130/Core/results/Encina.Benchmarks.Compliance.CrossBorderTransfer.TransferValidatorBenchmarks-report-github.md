```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.849 μs | 0.0218 μs | 0.0319 μs |  1.00 |    0.00 |    1 | 0.0591 | 0.0286 |      1 KB |        1.00 |
| &#39;Validate: approved transfer&#39;             | 3.498 μs | 0.0807 μs | 0.1208 μs |  1.89 |    0.07 |    2 | 0.1068 | 0.0534 |   1.91 KB |        1.91 |
| &#39;Validate: SCC agreement&#39;                 | 5.221 μs | 0.1772 μs | 0.2653 μs |  2.82 |    0.15 |    4 | 0.1526 | 0.0763 |   2.52 KB |        2.52 |
| &#39;Validate: TIA (deep cascade)&#39;            | 5.479 μs | 0.1788 μs | 0.2620 μs |  2.96 |    0.15 |    4 | 0.1678 | 0.0839 |   2.82 KB |        2.82 |
| &#39;Validate: block (full cascade)&#39;          | 4.812 μs | 0.0888 μs | 0.1302 μs |  2.60 |    0.08 |    3 | 0.1755 | 0.0839 |   2.87 KB |        2.87 |
