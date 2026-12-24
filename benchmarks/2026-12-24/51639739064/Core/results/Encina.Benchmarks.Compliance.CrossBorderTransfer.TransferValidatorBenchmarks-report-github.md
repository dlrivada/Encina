```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.29 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.589 μs | 0.6800 μs | 0.0373 μs |  1.00 |    0.00 |    1 | 0.0114 | 0.0095 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 2.726 μs | 0.8210 μs | 0.0450 μs |  1.72 |    0.04 |    2 | 0.0191 | 0.0153 |    1832 B |        1.85 |
| &#39;Validate: SCC agreement&#39;                 | 4.353 μs | 0.7945 μs | 0.0435 μs |  2.74 |    0.06 |    3 | 0.0305 | 0.0229 |    2576 B |        2.60 |
| &#39;Validate: TIA (deep cascade)&#39;            | 4.542 μs | 0.6631 μs | 0.0363 μs |  2.86 |    0.06 |    3 | 0.0305 | 0.0229 |    2888 B |        2.91 |
| &#39;Validate: block (full cascade)&#39;          | 4.260 μs | 2.9247 μs | 0.1603 μs |  2.68 |    0.10 |    3 | 0.0305 | 0.0229 |    2936 B |        2.96 |
