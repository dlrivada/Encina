```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 2.084 μs | 0.1181 μs | 0.1732 μs |  1.00 |    0.00 |    4 | 0.0725 | 0.0343 |    1280 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; | 1.122 μs | 0.0257 μs | 0.0385 μs |  0.54 |    0.05 |    1 | 0.0362 | 0.0172 |     656 B |        0.51 |
| &#39;Policy: get by ID&#39;                            | 1.655 μs | 0.0552 μs | 0.0792 μs |  0.80 |    0.07 |    3 | 0.0496 | 0.0248 |     864 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1.342 μs | 0.0331 μs | 0.0474 μs |  0.65 |    0.05 |    2 | 0.0381 | 0.0191 |     680 B |        0.53 |
