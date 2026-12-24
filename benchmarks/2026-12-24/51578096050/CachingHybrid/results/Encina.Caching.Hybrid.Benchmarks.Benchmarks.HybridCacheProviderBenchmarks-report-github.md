```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.063 μs | 0.2807 μs | 0.0154 μs |  0.87 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.111 μs | 0.2270 μs | 0.0124 μs |  0.90 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.229 μs | 0.0386 μs | 0.0021 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.041 μs | 0.0915 μs | 0.0050 μs |  0.85 | 0.0362 |     624 B |        1.24 |
