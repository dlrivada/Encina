```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.89GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.32 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 2.008 μs | 0.4248 μs | 0.0233 μs |  1.00 |    0.00 |    1 | 0.0114 | 0.0076 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 3.458 μs | 0.8916 μs | 0.0489 μs |  1.72 |    0.03 |    2 | 0.0191 | 0.0153 |    1832 B |        1.85 |
| &#39;Validate: SCC agreement&#39;                 | 5.747 μs | 2.5338 μs | 0.1389 μs |  2.86 |    0.07 |    3 | 0.0305 | 0.0229 |    2576 B |        2.60 |
| &#39;Validate: TIA (deep cascade)&#39;            | 5.846 μs | 0.5491 μs | 0.0301 μs |  2.91 |    0.03 |    3 | 0.0305 | 0.0229 |    2888 B |        2.91 |
| &#39;Validate: block (full cascade)&#39;          | 5.566 μs | 5.7571 μs | 0.3156 μs |  2.77 |    0.14 |    3 | 0.0305 | 0.0229 |    2936 B |        2.96 |
