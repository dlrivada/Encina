```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.296 μs | 0.0230 μs | 0.0013 μs |  0.84 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.363 μs | 0.1404 μs | 0.0077 μs |  0.89 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.540 μs | 0.1573 μs | 0.0086 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.236 μs | 0.1933 μs | 0.0106 μs |  0.80 | 0.0362 |     624 B |        1.24 |
