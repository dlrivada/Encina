```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.32GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 2.589 μs | 0.8200 μs | 0.0449 μs |  1.00 |    0.00 |    1 | 0.0381 | 0.0343 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 4.475 μs | 1.7189 μs | 0.0942 μs |  1.73 |    0.04 |    2 | 0.0687 | 0.0610 |    1864 B |        1.88 |
| &#39;Validate: SCC agreement&#39;                 | 6.654 μs | 2.2574 μs | 0.1237 μs |  2.57 |    0.06 |    3 | 0.0992 | 0.0916 |    2640 B |        2.66 |
| &#39;Validate: TIA (deep cascade)&#39;            | 7.145 μs | 2.3825 μs | 0.1306 μs |  2.76 |    0.06 |    3 | 0.1144 | 0.1068 |    2952 B |        2.98 |
| &#39;Validate: block (full cascade)&#39;          | 6.528 μs | 2.7936 μs | 0.1531 μs |  2.52 |    0.06 |    3 | 0.1144 | 0.1068 |    2944 B |        2.97 |
