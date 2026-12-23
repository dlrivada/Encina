```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1.949 μs | 0.3753 μs | 0.0206 μs |  1.00 |    2 | 0.0725 | 0.0343 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; | 1.150 μs | 0.1484 μs | 0.0081 μs |  0.59 |    1 | 0.0362 | 0.0172 |     624 B |        0.51 |
| &#39;Policy: get by ID&#39;                            | 1.563 μs | 0.2834 μs | 0.0155 μs |  0.80 |    1 | 0.0496 | 0.0248 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1.370 μs | 0.5400 μs | 0.0296 μs |  0.70 |    1 | 0.0381 | 0.0191 |     648 B |        0.53 |
