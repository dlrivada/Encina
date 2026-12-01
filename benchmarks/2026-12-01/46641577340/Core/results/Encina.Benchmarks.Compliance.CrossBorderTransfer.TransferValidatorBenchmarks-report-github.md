```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.32 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.981 μs | 0.7515 μs | 0.0412 μs |  1.00 |    0.00 |    1 | 0.0572 | 0.0267 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 4.149 μs | 5.4962 μs | 0.3013 μs |  2.10 |    0.14 |    2 | 0.1106 | 0.0534 |    1864 B |        1.88 |
| &#39;Validate: SCC agreement&#39;                 | 6.257 μs | 0.5798 μs | 0.0318 μs |  3.16 |    0.06 |    3 | 0.1526 | 0.0763 |    2640 B |        2.66 |
| &#39;Validate: TIA (deep cascade)&#39;            | 6.054 μs | 3.3065 μs | 0.1812 μs |  3.06 |    0.10 |    3 | 0.1755 | 0.0839 |    2952 B |        2.98 |
| &#39;Validate: block (full cascade)&#39;          | 5.608 μs | 4.2874 μs | 0.2350 μs |  2.83 |    0.11 |    3 | 0.1755 | 0.0839 |    2944 B |        2.97 |
