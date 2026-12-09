```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.6 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.299 μs | 0.0937 μs | 0.0051 μs |  0.83 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.343 μs | 0.2287 μs | 0.0125 μs |  0.86 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.561 μs | 0.1054 μs | 0.0058 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.288 μs | 0.1460 μs | 0.0080 μs |  0.83 | 0.0362 |     624 B |        1.24 |
