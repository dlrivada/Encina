```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error    | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|---------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 2.475 μs | 3.699 μs | 0.2028 μs |  1.00 |    0.00 |    1 | 0.0572 | 0.0267 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 4.063 μs | 1.179 μs | 0.0646 μs |  1.65 |    0.11 |    2 | 0.1068 | 0.0534 |    1864 B |        1.88 |
| &#39;Validate: SCC agreement&#39;                 | 7.196 μs | 8.657 μs | 0.4745 μs |  2.92 |    0.26 |    3 | 0.1526 | 0.0763 |    2640 B |        2.66 |
| &#39;Validate: TIA (deep cascade)&#39;            | 7.911 μs | 7.480 μs | 0.4100 μs |  3.21 |    0.26 |    3 | 0.1678 | 0.0763 |    2952 B |        2.98 |
| &#39;Validate: block (full cascade)&#39;          | 7.396 μs | 6.598 μs | 0.3616 μs |  3.00 |    0.24 |    3 | 0.1678 | 0.0763 |    2944 B |        2.97 |
