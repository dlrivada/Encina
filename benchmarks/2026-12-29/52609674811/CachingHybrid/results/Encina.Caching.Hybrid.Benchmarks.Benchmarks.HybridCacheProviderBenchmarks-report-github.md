```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.321 μs | 0.1817 μs | 0.0100 μs |  0.81 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.371 μs | 0.0152 μs | 0.0008 μs |  0.84 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.623 μs | 0.2208 μs | 0.0121 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.314 μs | 0.1228 μs | 0.0067 μs |  0.81 | 0.0362 |     624 B |        1.24 |
