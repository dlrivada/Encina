```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.293 μs | 0.0773 μs | 0.0042 μs |  0.86 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.310 μs | 0.2707 μs | 0.0148 μs |  0.88 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.495 μs | 0.1580 μs | 0.0087 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.234 μs | 0.0314 μs | 0.0017 μs |  0.83 | 0.0362 |     624 B |        1.24 |
