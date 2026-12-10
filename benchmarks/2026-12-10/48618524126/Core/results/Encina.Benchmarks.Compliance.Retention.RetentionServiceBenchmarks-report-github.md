```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 2.036 μs | 0.9229 μs | 0.0506 μs |  1.00 |    0.00 |    2 | 0.0725 | 0.0343 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; | 1.166 μs | 1.2907 μs | 0.0707 μs |  0.57 |    0.03 |    1 | 0.0362 | 0.0172 |     624 B |        0.51 |
| &#39;Policy: get by ID&#39;                            | 1.707 μs | 1.0058 μs | 0.0551 μs |  0.84 |    0.03 |    2 | 0.0496 | 0.0248 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1.320 μs | 0.6941 μs | 0.0380 μs |  0.65 |    0.02 |    1 | 0.0381 | 0.0191 |     648 B |        0.53 |
