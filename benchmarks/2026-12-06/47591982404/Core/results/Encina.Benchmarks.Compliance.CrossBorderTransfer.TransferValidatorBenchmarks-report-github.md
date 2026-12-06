```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.03GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.55 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 2.387 μs | 0.0211 μs | 0.0315 μs |  1.00 |    0.00 |    1 | 0.0114 | 0.0076 |   1.03 KB |        1.00 |
| &#39;Validate: approved transfer&#39;             | 4.077 μs | 0.0499 μs | 0.0747 μs |  1.71 |    0.04 |    2 | 0.0191 | 0.0153 |   1.95 KB |        1.89 |
| &#39;Validate: SCC agreement&#39;                 | 6.362 μs | 0.1612 μs | 0.2312 μs |  2.67 |    0.10 |    3 | 0.0305 | 0.0229 |   2.58 KB |        2.50 |
| &#39;Validate: TIA (deep cascade)&#39;            | 6.523 μs | 0.1927 μs | 0.2885 μs |  2.73 |    0.12 |    3 | 0.0305 | 0.0229 |   2.88 KB |        2.80 |
| &#39;Validate: block (full cascade)&#39;          | 6.305 μs | 0.1241 μs | 0.1857 μs |  2.64 |    0.08 |    3 | 0.0305 | 0.0229 |   2.88 KB |        2.79 |
