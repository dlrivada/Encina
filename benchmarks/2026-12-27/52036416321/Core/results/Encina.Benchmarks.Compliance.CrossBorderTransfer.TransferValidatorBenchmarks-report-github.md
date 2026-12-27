```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.569 μs | 0.0223 μs | 0.0320 μs |  1.00 |    0.00 |    1 | 0.0114 | 0.0095 |      1 KB |        1.00 |
| &#39;Validate: approved transfer&#39;             | 2.663 μs | 0.0298 μs | 0.0445 μs |  1.70 |    0.04 |    2 | 0.0191 | 0.0153 |   1.91 KB |        1.91 |
| &#39;Validate: SCC agreement&#39;                 | 4.166 μs | 0.0364 μs | 0.0533 μs |  2.66 |    0.06 |    3 | 0.0305 | 0.0229 |   2.52 KB |        2.52 |
| &#39;Validate: TIA (deep cascade)&#39;            | 4.421 μs | 0.0913 μs | 0.1309 μs |  2.82 |    0.10 |    4 | 0.0305 | 0.0229 |   2.82 KB |        2.82 |
| &#39;Validate: block (full cascade)&#39;          | 4.144 μs | 0.1150 μs | 0.1686 μs |  2.64 |    0.12 |    3 | 0.0305 | 0.0229 |   2.87 KB |        2.87 |
