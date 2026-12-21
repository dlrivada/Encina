```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.040 μs | 0.1327 μs | 0.0073 μs |  0.86 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.113 μs | 0.0432 μs | 0.0024 μs |  0.92 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.206 μs | 0.3499 μs | 0.0192 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.019 μs | 0.1023 μs | 0.0056 μs |  0.85 | 0.0362 |     624 B |        1.24 |
