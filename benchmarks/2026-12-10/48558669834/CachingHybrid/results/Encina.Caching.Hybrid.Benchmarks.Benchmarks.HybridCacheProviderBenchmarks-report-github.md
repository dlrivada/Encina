```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.66 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.060 μs | 0.0334 μs | 0.0018 μs |  0.86 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.139 μs | 0.2845 μs | 0.0156 μs |  0.93 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.226 μs | 0.0560 μs | 0.0031 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.064 μs | 0.2823 μs | 0.0155 μs |  0.87 | 0.0362 |     624 B |        1.24 |
