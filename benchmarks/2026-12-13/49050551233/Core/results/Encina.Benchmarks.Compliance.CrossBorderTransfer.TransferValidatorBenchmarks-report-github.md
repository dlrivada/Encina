```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.02 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.921 μs | 0.0543 μs | 0.0813 μs |  1.00 |    0.00 |    1 | 0.0114 | 0.0076 |   1.03 KB |        1.00 |
| &#39;Validate: approved transfer&#39;             | 3.223 μs | 0.0985 μs | 0.1474 μs |  1.68 |    0.10 |    2 | 0.0191 | 0.0153 |   1.91 KB |        1.86 |
| &#39;Validate: SCC agreement&#39;                 | 5.288 μs | 0.1700 μs | 0.2544 μs |  2.76 |    0.18 |    4 | 0.0305 | 0.0229 |   2.52 KB |        2.44 |
| &#39;Validate: TIA (deep cascade)&#39;            | 4.664 μs | 0.1226 μs | 0.1797 μs |  2.43 |    0.14 |    3 | 0.0305 | 0.0229 |   2.82 KB |        2.73 |
| &#39;Validate: block (full cascade)&#39;          | 4.643 μs | 0.2975 μs | 0.4361 μs |  2.42 |    0.25 |    3 | 0.0305 | 0.0229 |   2.87 KB |        2.78 |
