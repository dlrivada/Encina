```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Legal hold: place (cross-aggregate)&#39;      | 1.501 μs | 0.1614 μs | 0.0088 μs |  1.00 |    0.00 |    2 | 0.0553 | 0.0267 |     928 B |        1.00 |
| &#39;Legal hold: lift&#39;                         | 1.392 μs | 1.1550 μs | 0.0633 μs |  0.93 |    0.04 |    2 | 0.0381 | 0.0191 |     648 B |        0.70 |
| &#39;Legal hold: has active holds (read-only)&#39; | 1.077 μs | 0.1963 μs | 0.0108 μs |  0.72 |    0.01 |    1 | 0.0324 | 0.0153 |     544 B |        0.59 |
