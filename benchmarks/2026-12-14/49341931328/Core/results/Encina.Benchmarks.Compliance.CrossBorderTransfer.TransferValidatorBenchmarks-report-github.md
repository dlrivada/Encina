```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.74 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 2.165 μs | 0.4943 μs | 0.0271 μs |  1.00 |    0.00 |    1 | 0.0114 | 0.0076 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 3.622 μs | 0.4178 μs | 0.0229 μs |  1.67 |    0.02 |    2 | 0.0191 | 0.0153 |    1832 B |        1.85 |
| &#39;Validate: SCC agreement&#39;                 | 5.908 μs | 2.9290 μs | 0.1605 μs |  2.73 |    0.07 |    3 | 0.0305 | 0.0229 |    2576 B |        2.60 |
| &#39;Validate: TIA (deep cascade)&#39;            | 5.968 μs | 7.6630 μs | 0.4200 μs |  2.76 |    0.17 |    3 | 0.0305 | 0.0229 |    2888 B |        2.91 |
| &#39;Validate: block (full cascade)&#39;          | 5.250 μs | 3.8246 μs | 0.2096 μs |  2.43 |    0.09 |    3 | 0.0305 | 0.0229 |    2936 B |        2.96 |
