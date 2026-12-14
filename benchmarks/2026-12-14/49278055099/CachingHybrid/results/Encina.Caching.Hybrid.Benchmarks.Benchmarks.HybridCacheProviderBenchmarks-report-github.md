```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.91GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.312 μs | 0.1370 μs | 0.0075 μs |  0.83 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.356 μs | 0.1372 μs | 0.0075 μs |  0.86 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.584 μs | 0.0145 μs | 0.0008 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.270 μs | 0.0757 μs | 0.0042 μs |  0.80 | 0.0362 |     624 B |        1.24 |
