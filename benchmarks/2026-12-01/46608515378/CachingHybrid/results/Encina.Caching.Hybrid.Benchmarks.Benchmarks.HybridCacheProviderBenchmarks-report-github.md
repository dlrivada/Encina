```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.07 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.354 μs | 0.2822 μs | 0.0155 μs |  0.85 | 0.0362 |     616 B |        1.24 |
| ExistsAsync_True   | 1.414 μs | 0.0765 μs | 0.0042 μs |  0.89 | 0.0362 |     616 B |        1.24 |
| GetAsync_CacheHit  | 1.597 μs | 0.1021 μs | 0.0056 μs |  1.00 | 0.0286 |     496 B |        1.00 |
| GetAsync_CacheMiss | 1.314 μs | 0.0966 μs | 0.0053 μs |  0.82 | 0.0362 |     616 B |        1.24 |
