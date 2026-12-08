```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.61 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.064 μs | 0.1298 μs | 0.0071 μs |  0.87 |    0.01 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.127 μs | 0.3870 μs | 0.0212 μs |  0.92 |    0.02 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.223 μs | 0.1305 μs | 0.0072 μs |  1.00 |    0.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.038 μs | 0.1451 μs | 0.0080 μs |  0.85 |    0.01 | 0.0362 |     624 B |        1.24 |
