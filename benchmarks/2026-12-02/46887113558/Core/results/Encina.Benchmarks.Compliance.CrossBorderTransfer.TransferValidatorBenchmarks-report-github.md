```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.497 μs | 0.4196 μs | 0.0230 μs |  1.00 |    0.00 |    1 | 0.0591 | 0.0286 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 3.028 μs | 1.9402 μs | 0.1064 μs |  2.02 |    0.07 |    2 | 0.1106 | 0.0534 |    1864 B |        1.88 |
| &#39;Validate: SCC agreement&#39;                 | 4.642 μs | 3.1717 μs | 0.1739 μs |  3.10 |    0.11 |    3 | 0.1526 | 0.0763 |    2640 B |        2.66 |
| &#39;Validate: TIA (deep cascade)&#39;            | 4.320 μs | 2.3941 μs | 0.1312 μs |  2.89 |    0.09 |    3 | 0.1755 | 0.0839 |    2952 B |        2.98 |
| &#39;Validate: block (full cascade)&#39;          | 3.980 μs | 2.2130 μs | 0.1213 μs |  2.66 |    0.08 |    3 | 0.1755 | 0.0839 |    2944 B |        2.97 |
