```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.58 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.317 μs | 0.4757 μs | 0.0261 μs |  0.83 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.393 μs | 0.1064 μs | 0.0058 μs |  0.88 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.583 μs | 0.0920 μs | 0.0050 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.286 μs | 0.0258 μs | 0.0014 μs |  0.81 | 0.0362 |     624 B |        1.24 |
