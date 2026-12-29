```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.25 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 2.351 μs | 0.8046 μs | 0.0441 μs |  1.00 |    0.00 |    1 | 0.0114 | 0.0076 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 4.005 μs | 0.6199 μs | 0.0340 μs |  1.70 |    0.03 |    2 | 0.0191 | 0.0153 |    1832 B |        1.85 |
| &#39;Validate: SCC agreement&#39;                 | 6.255 μs | 1.1805 μs | 0.0647 μs |  2.66 |    0.05 |    3 | 0.0305 | 0.0229 |    2576 B |        2.60 |
| &#39;Validate: TIA (deep cascade)&#39;            | 6.631 μs | 2.3037 μs | 0.1263 μs |  2.82 |    0.06 |    3 | 0.0305 | 0.0229 |    2888 B |        2.91 |
| &#39;Validate: block (full cascade)&#39;          | 6.098 μs | 2.1849 μs | 0.1198 μs |  2.59 |    0.06 |    3 | 0.0305 | 0.0229 |    2936 B |        2.96 |
