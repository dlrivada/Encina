```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1.947 μs | 0.0390 μs | 0.0572 μs |  1.00 |    0.00 |    4 | 0.0725 | 0.0343 |    1280 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; | 1.138 μs | 0.0287 μs | 0.0429 μs |  0.59 |    0.03 |    1 | 0.0362 | 0.0172 |     656 B |        0.51 |
| &#39;Policy: get by ID&#39;                            | 1.626 μs | 0.0265 μs | 0.0396 μs |  0.84 |    0.03 |    3 | 0.0496 | 0.0248 |     864 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1.339 μs | 0.0222 μs | 0.0319 μs |  0.69 |    0.03 |    2 | 0.0381 | 0.0191 |     680 B |        0.53 |
