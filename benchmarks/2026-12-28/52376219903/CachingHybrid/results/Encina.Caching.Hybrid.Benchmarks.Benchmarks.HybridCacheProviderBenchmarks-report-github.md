```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.76 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.319 μs | 0.0574 μs | 0.0031 μs |  0.85 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.348 μs | 0.0267 μs | 0.0015 μs |  0.87 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.549 μs | 0.1943 μs | 0.0107 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.272 μs | 0.0318 μs | 0.0017 μs |  0.82 | 0.0362 |     624 B |        1.24 |
