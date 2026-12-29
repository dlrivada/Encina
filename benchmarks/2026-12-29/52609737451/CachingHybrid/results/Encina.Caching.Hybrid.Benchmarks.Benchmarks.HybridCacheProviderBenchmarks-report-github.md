```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.040 μs | 0.0394 μs | 0.0022 μs |  0.87 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.085 μs | 0.1636 μs | 0.0090 μs |  0.91 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.197 μs | 0.1326 μs | 0.0073 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.033 μs | 0.2127 μs | 0.0117 μs |  0.86 | 0.0362 |     624 B |        1.24 |
