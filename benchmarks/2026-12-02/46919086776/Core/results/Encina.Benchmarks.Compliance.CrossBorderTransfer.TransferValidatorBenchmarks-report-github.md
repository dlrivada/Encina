```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.40GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.533 μs | 0.4076 μs | 0.0223 μs |  1.00 |    0.00 |    1 | 0.0591 | 0.0286 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 3.253 μs | 1.7233 μs | 0.0945 μs |  2.12 |    0.06 |    2 | 0.1106 | 0.0534 |    1864 B |        1.88 |
| &#39;Validate: SCC agreement&#39;                 | 4.840 μs | 3.7674 μs | 0.2065 μs |  3.16 |    0.12 |    3 | 0.1526 | 0.0763 |    2640 B |        2.66 |
| &#39;Validate: TIA (deep cascade)&#39;            | 4.877 μs | 2.3016 μs | 0.1262 μs |  3.18 |    0.08 |    3 | 0.1755 | 0.0839 |    2952 B |        2.98 |
| &#39;Validate: block (full cascade)&#39;          | 4.747 μs | 2.2147 μs | 0.1214 μs |  3.10 |    0.08 |    3 | 0.1755 | 0.0839 |    2944 B |        2.97 |
