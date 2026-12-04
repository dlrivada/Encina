```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.97 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.298 μs | 0.0252 μs | 0.0014 μs |  0.80 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.401 μs | 0.0720 μs | 0.0039 μs |  0.87 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.614 μs | 0.1124 μs | 0.0062 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.297 μs | 0.0595 μs | 0.0033 μs |  0.80 | 0.0362 |     624 B |        1.24 |
