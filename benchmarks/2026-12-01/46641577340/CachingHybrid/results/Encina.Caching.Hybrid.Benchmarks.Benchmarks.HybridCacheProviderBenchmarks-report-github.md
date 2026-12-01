```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.069 μs | 0.0241 μs | 0.0013 μs |  0.83 |    0.06 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.160 μs | 0.2537 μs | 0.0139 μs |  0.90 |    0.06 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.292 μs | 1.8992 μs | 0.1041 μs |  1.00 |    0.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.071 μs | 0.1227 μs | 0.0067 μs |  0.83 |    0.06 | 0.0362 |     624 B |        1.24 |
