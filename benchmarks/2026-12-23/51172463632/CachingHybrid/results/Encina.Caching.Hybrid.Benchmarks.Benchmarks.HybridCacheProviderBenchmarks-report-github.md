```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.250 μs | 0.0254 μs | 0.0014 μs |  0.78 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.367 μs | 0.4430 μs | 0.0243 μs |  0.85 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.612 μs | 0.2227 μs | 0.0122 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.261 μs | 0.1262 μs | 0.0069 μs |  0.78 | 0.0362 |     624 B |        1.24 |
