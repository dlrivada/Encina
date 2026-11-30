```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.97 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.332 μs | 0.0450 μs | 0.0025 μs |  0.81 |    0.01 | 0.0362 |     616 B |        1.24 |
| ExistsAsync_True   | 1.423 μs | 0.3466 μs | 0.0190 μs |  0.86 |    0.02 | 0.0362 |     616 B |        1.24 |
| GetAsync_CacheHit  | 1.647 μs | 0.5155 μs | 0.0283 μs |  1.00 |    0.00 | 0.0286 |     496 B |        1.00 |
| GetAsync_CacheMiss | 1.340 μs | 0.3170 μs | 0.0174 μs |  0.81 |    0.02 | 0.0362 |     616 B |        1.24 |
