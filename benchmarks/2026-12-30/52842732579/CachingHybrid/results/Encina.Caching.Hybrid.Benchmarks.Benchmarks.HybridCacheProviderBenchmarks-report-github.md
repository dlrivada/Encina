```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.55GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.77 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.030 μs | 0.1882 μs | 0.0103 μs |  0.83 | 0.0057 |     624 B |        1.24 |
| ExistsAsync_True   | 1.085 μs | 0.1016 μs | 0.0056 μs |  0.87 | 0.0057 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.242 μs | 0.1846 μs | 0.0101 μs |  1.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.030 μs | 0.1403 μs | 0.0077 μs |  0.83 | 0.0057 |     624 B |        1.24 |
