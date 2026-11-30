```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.389 μs | 0.0615 μs | 0.0034 μs |  0.82 | 0.0362 |     616 B |        1.24 |
| ExistsAsync_True   | 1.381 μs | 0.0558 μs | 0.0031 μs |  0.82 | 0.0362 |     616 B |        1.24 |
| GetAsync_CacheHit  | 1.690 μs | 0.1443 μs | 0.0079 μs |  1.00 | 0.0286 |     496 B |        1.00 |
| GetAsync_CacheMiss | 1.329 μs | 0.0791 μs | 0.0043 μs |  0.79 | 0.0362 |     616 B |        1.24 |
