```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Legal hold: place (cross-aggregate)&#39;      | 1.617 μs | 0.3370 μs | 0.0185 μs |  1.00 |    3 | 0.0553 | 0.0267 |     928 B |        1.00 |
| &#39;Legal hold: lift&#39;                         | 1.315 μs | 0.0630 μs | 0.0035 μs |  0.81 |    2 | 0.0381 | 0.0191 |     648 B |        0.70 |
| &#39;Legal hold: has active holds (read-only)&#39; | 1.075 μs | 0.1640 μs | 0.0090 μs |  0.67 |    1 | 0.0324 | 0.0153 |     544 B |        0.59 |
