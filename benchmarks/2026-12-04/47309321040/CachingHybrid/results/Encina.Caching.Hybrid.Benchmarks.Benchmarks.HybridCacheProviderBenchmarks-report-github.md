```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.95 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.354 μs | 0.0746 μs | 0.0041 μs |  0.86 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.420 μs | 0.0675 μs | 0.0037 μs |  0.90 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.575 μs | 0.1454 μs | 0.0080 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.347 μs | 0.1054 μs | 0.0058 μs |  0.85 | 0.0362 |     624 B |        1.24 |
