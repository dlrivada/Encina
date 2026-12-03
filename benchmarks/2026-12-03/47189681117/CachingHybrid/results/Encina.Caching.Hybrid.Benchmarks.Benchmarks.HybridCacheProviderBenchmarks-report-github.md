```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.96 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.350 μs | 0.0401 μs | 0.0022 μs |  0.85 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.411 μs | 0.0514 μs | 0.0028 μs |  0.89 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.594 μs | 0.0228 μs | 0.0013 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.315 μs | 0.0062 μs | 0.0003 μs |  0.83 | 0.0362 |     624 B |        1.24 |
