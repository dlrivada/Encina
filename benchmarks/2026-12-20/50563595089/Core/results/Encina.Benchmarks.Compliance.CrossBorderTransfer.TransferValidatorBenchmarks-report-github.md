```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.599 μs | 0.0851 μs | 0.1274 μs |  1.00 |    0.00 |    1 | 0.0591 | 0.0286 |      1 KB |        1.00 |
| &#39;Validate: approved transfer&#39;             | 3.033 μs | 0.1583 μs | 0.2320 μs |  1.91 |    0.21 |    2 | 0.1068 | 0.0534 |   1.91 KB |        1.91 |
| &#39;Validate: SCC agreement&#39;                 | 4.286 μs | 0.2118 μs | 0.3105 μs |  2.70 |    0.29 |    3 | 0.1526 | 0.0763 |    2.7 KB |        2.70 |
| &#39;Validate: TIA (deep cascade)&#39;            | 4.812 μs | 0.2935 μs | 0.4302 μs |  3.03 |    0.36 |    3 | 0.1678 | 0.0839 |   2.82 KB |        2.82 |
| &#39;Validate: block (full cascade)&#39;          | 4.577 μs | 0.2141 μs | 0.3205 μs |  2.88 |    0.31 |    3 | 0.1755 | 0.0839 |   2.87 KB |        2.87 |
